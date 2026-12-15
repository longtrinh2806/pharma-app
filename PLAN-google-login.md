# Plan: Login with Google

> Trạng thái: DRAFT — chưa implement. Cần review trước khi bắt tay.
> Ngày: 2026-09-06
> Hướng: **Variant A** — `Password` giữ NOT NULL; user mới đăng nhập Google lần đầu **bắt buộc đặt mật khẩu** trước khi account được tạo.

## 1. Quyết định đã chốt

| Vấn đề | Lựa chọn | Lý do |
|---|---|---|
| Luồng OAuth | **Google Identity Services (GIS) — ID token** | Chỉ cần xác thực danh tính, không gọi Google API. Hợp pattern BE hiện tại (nhận token → sinh JWT nội bộ). Không cần `client_secret`, không cần redirect URI. |
| `Password` | **Giữ NOT NULL** | Mọi user luôn có credential thật → đăng nhập được cả email/password lẫn Google; có recovery khi mất Google. Không cần migration đổi cột sang nullable, `Login.cs` không phải sửa. |
| User mới qua Google | **Bắt buộc đặt mật khẩu ngay lần đầu** (2 bước) | State "user chưa hoàn tất" nằm ở Redis, không phải DB → DB luôn thoả NOT NULL. |
| Account linking | **Auto-link theo email** với user Local sẵn có, chỉ khi `email_verified == true` | User Local đã có mật khẩu → không hỏi lại. Account trong DB = chủ email đã qua OTP; Google cũng verify cùng email. |
| Matching | Ưu tiên `ExternalId` (Google `sub`), fallback `Email` | `sub` bất biến; email Google có thể đổi. |
| 2FA | Google login của user đã bật 2FA **vẫn qua** bước TOTP | Không cho Google login thành đường vòng phá 2FA. (User mới vừa tạo thì chưa thể có 2FA.) |
| FE library | `@react-oauth/google` | Wrapper gọn, có sẵn `<GoogleLogin>` + provider. |
| Vị trí nút | Chỉ ở màn Login | "Đăng nhập Google" tự lo tạo account. |

## 2. Ba kết cục của `POST /authentication/login/google`

| Trường hợp | Response | FE làm gì |
|---|---|---|
| Email chưa từng có trong hệ thống | `{ requiresPasswordSetup: true, setupToken }` | Hiện form đặt mật khẩu → gọi `google/complete-signup` |
| User tồn tại (Local đã auto-link, hoặc Google cũ), **có** 2FA | `{ requiresTwoFactor: true, twoFactorToken }` | Chuyển bước nhập TOTP → gọi `login/two-factor` (endpoint cũ) |
| User tồn tại, **không** 2FA | `{ accessToken }` + Set-Cookie refreshToken | Lưu token, `navigate('/home')` |

## 3. Cấu hình / Secrets

- Tạo OAuth 2.0 Client ID (type: Web application) trên Google Cloud Console.
  - Authorized JavaScript origins: `http://localhost:5173` (dev), domain prod sau này.
  - Không cần Authorized redirect URIs (GIS ID-token flow).
- Backend env var mới: `GOOGLE_CLIENT_ID`.
- Frontend env var mới: `VITE_GOOGLE_CLIENT_ID` (thêm vào `pharma-ui-web/.env` + `.env.example` nếu có).
- Không có `client_secret` trong luồng này.

## 4. Backend — `pharma-identity-service`

### 4.1 Package
- Thêm `Google.Apis.Auth` vào `Pharma.Identity.Infrastructure.csproj`.

### 4.2 Domain — `Pharma.Identity.Domain/Entities/User.cs`
- `Password` **giữ nguyên** `required string`.
- Thêm:
  - `AuthProvider AuthProvider { get; set; }` — enum mới `Local = 0`, `Google = 1`. (Nghĩa: cách account được **tạo ra**. User Local auto-link Google vẫn là `Local` nhưng có `ExternalId`.)
  - `string? ExternalId { get; set; }` — Google `sub`.
  - `bool IsEmailVerified { get; set; }` — `true` cho user tạo qua Google (đã chốt làm luôn — rẻ, hữu ích cho audit).
- **Không** thêm domain method — `LoginWithGoogle.Handler` tự set field như `Register.Handler` (nhất quán code cũ, invariant ở application layer):
  - Tạo mới: `new User { ..., AuthProvider = Google, ExternalId = sub, IsEmailVerified = true }`.
  - Auto-link user Local: chỉ gán `ExternalId` khi đang `null` (guard chống chiếm tài khoản), giữ `AuthProvider = Local`.
- Enum `AuthProvider` đặt ở `Pharma.Identity.Domain/Enums/AuthProvider.cs`.

### 4.3 Persistence
- `UserConfiguration.cs`:
  - `ExternalId`: `HasMaxLength(255)`, nullable.
  - Filtered unique index `(ExternalId)` WHERE `external_id IS NOT NULL` (chống 2 user cùng 1 Google account).
  - `AuthProvider`: lưu dạng **`string`** — `.HasConversion<string>()` + `.HasMaxLength(20)`, `IsRequired()` (đã chốt: ưu tiên đọc DB dễ).
- Migration mới `AlterUserTableAddExternalAuth`:
  - thêm `auth_provider varchar(20) NOT NULL DEFAULT 'Local'`
  - thêm `external_id varchar(255) NULL`
  - thêm `is_email_verified boolean NOT NULL DEFAULT false`
  - filtered unique index trên `external_id`
  - **Không** đụng cột `password`.
  - Backfill (đã làm trong `Up()`): `auth_provider` → default `'Local'` lo; thêm `UPDATE ... SET is_email_verified = true` cho toàn bộ user hiện có (mọi user cũ đều đã hoàn tất đăng ký qua email OTP `ValidateEmailOtp` nên email đã verified).
- Apply qua `MigrationExtensions` như các migration trước.
- `Persistence/WriteDbContextFactory.cs` (`IDesignTimeDbContextFactory<WriteDbContext>`) — để `dotnet ef` không cần load app host / đống env var JWT-Redis-RabbitMQ; chỉ đọc `DB_CONNECTION_STRING` (fallback local dev).

### 4.4 Application layer

#### `Constant.cs`
- `CacheKeys.GoogleSignupSession(string setupToken)` → `"google-signup-session:{token}"`.
- `CacheExpiration.GoogleSignupSessionMinutes = 15`.

#### File mới: `Features/Authentication/DTOs/GoogleSignupSessionDto.cs`
`record GoogleSignupSessionDto(string Email, string ExternalId, string? FirstName, string? LastName);`

#### File mới: `Features/Authentication/DTOs/GoogleLoginResponse.cs`
`record GoogleLoginResponse(bool RequiresPasswordSetup, string? SetupToken, bool RequiresTwoFactor, string? AccessToken, string? RefreshToken, string? TwoFactorToken);`

#### File mới: `Features/Authentication/Commands/LoginWithGoogle.cs`
- `record Command(string Credential) : IRequest<OperationResult<GoogleLoginResponse>>`
- `Validator`: `Credential` NotEmpty.
- `Handler`:
  1. `IGoogleTokenValidator.ValidateAsync(credential)` → `GoogleUserInfo(Subject, Email, EmailVerified, GivenName, FamilyName)`; `null` → `BadRequest("Invalid Google token")`.
  2. `!EmailVerified` → `BadRequest("Google email not verified")`.
  3. Tìm user theo `ExternalId == Subject`.
     - Thấy → tới bước 6.
  4. Không thấy → tìm user theo `Email`:
     - Thấy (user Local) → `user.LinkGoogle(Subject)`, `UpdateAsync` → tới bước 6.
  5. Vẫn không có user → **luồng đặt mật khẩu**:
     - `setupToken = Guid.NewGuid().ToString("N")`.
     - Cache `GoogleSignupSessionDto(Email, Subject, GivenName, FamilyName)` với key `GoogleSignupSession(setupToken)`, TTL 15p.
     - return `Ok(new GoogleLoginResponse(RequiresPasswordSetup: true, SetupToken: setupToken, RequiresTwoFactor: false, null, null, null))`.
  6. `user.IsAccountLocked` → `BadRequest("Account is locked")`.
  7. `user.IsTwoFactorEnabled` → `ILoginResponseFactory.RequireTwoFactorAsync(user)` → map sang `GoogleLoginResponse(RequiresTwoFactor: true, TwoFactorToken: ...)`.
  8. Ngược lại → `ILoginResponseFactory.IssueTokensAsync(user)` → map sang `GoogleLoginResponse(AccessToken, RefreshToken)`.

#### File mới: `Features/Authentication/Commands/CompleteGoogleSignup.cs`
- `record Command(string SetupToken, string Password, string ConfirmPassword) : IRequest<OperationResult<LoginResponse>>`
- `Validator`: `SetupToken` NotEmpty; `Password` NotEmpty + MinimumLength(12); `ConfirmPassword` Equal(Password). (Giống `Register.Validator`.)
- `Handler`:
  1. `cachingService.GetAsync<GoogleSignupSessionDto>(GoogleSignupSession(setupToken))`; `null` → `BadRequest("Signup session expired. Please sign in with Google again.")`.
  2. Double-check `userRepository` chưa có user theo `Email` **và** theo `ExternalId` (chống race / double-submit) → nếu có → `BadRequest("Account already exists")` + xoá cache.
  3. `var user = User.CreateFromGoogle(session.Email, hasher.HashValue(request.Password), session.FirstName, session.LastName, session.ExternalId); user.UserId = Ulid.NewUlid();`
  4. `userRepository.AddAsync(user)`.
  5. `cachingService.RemoveAsync(...)`.
  6. `ILoginResponseFactory.IssueTokensAsync(user)` → `LoginResponse(accessToken, refreshToken)`.
  7. (2FA không áp dụng — user vừa tạo.)

#### Refactor dùng chung: `Application/Services/ILoginResponseFactory.cs` (+ impl trong Application, không cần Infrastructure)
Rút 2 private helper khỏi `Login.Handler`:
```
Task<LoginResponse> IssueTokensAsync(User user, CancellationToken ct);   // = HandleSuccessfulLoginAsync
Task<OperationResult<LoginResponse>> RequireTwoFactorAsync(User user, CancellationToken ct); // = HandleTwoFactorRequiredAsync
```
- Dependencies của factory: `IJwtTokenService`, `ICachingService`, `IJwtTokenConfiguration`, `IPublisher`, `IGenericRepository<User>`, `ILogger`.
- `Login.Handler`, `LoginWithGoogle.Handler`, `CompleteGoogleSignup.Handler` đều gọi factory. 3 call site + logic không tầm thường → tách là hợp lý (CLAUDE.md mục 2 vẫn ok).
- `VerifyTwoFactorLogin` cũng có thể chuyển sang factory (nice-to-have, không bắt buộc trong scope này).

### 4.5 Infrastructure — Google token validation
- File mới `Application/Services/IGoogleTokenValidator.cs`:
  `Task<GoogleUserInfo?> ValidateAsync(string credential, CancellationToken ct);`
  + `record GoogleUserInfo(string Subject, string Email, bool EmailVerified, string? GivenName, string? FamilyName);`
- File mới `Infrastructure/Services/GoogleTokenValidator.cs`:
  - `GoogleJsonWebSignature.ValidateAsync(credential, new ValidationSettings { Audience = new[] { config.ClientId } })`.
  - Bắt `InvalidJwtException` / mọi exception → trả `null`.
  - Map `Payload` (`Subject`, `Email`, `EmailVerified`, `GivenName`, `FamilyName`) → `GoogleUserInfo`.
- File mới `Infrastructure/Configurations/GoogleAuthConfiguration.cs`: `{ string ClientId }`.
- `Infrastructure/DependencyInjection.cs`:
  - đọc `GOOGLE_CLIENT_ID` env var, `services.AddSingleton(new GoogleAuthConfiguration { ClientId = ... })`.
  - `services.AddScoped<IGoogleTokenValidator, GoogleTokenValidator>()`.
  - `services.AddScoped<ILoginResponseFactory, LoginResponseFactory>()` (nếu impl để ở Application thì đăng ký ở `Application/DependencyInjection.cs`).

### 4.6 API — `AuthenticationController.cs`
- Action mới:
```
[HttpPost("login/google")]
public async Task<IResult> LoginWithGoogleAsync([FromBody] GoogleLoginRequest request, CancellationToken ct)
```
  - `GoogleLoginRequest(string Credential)` — DTO mới.
  - Nếu `result.Value.RefreshToken is not null` → `SetRefreshTokenCookie`.
  - Trả `HttpGoogleLoginResponse(RequiresPasswordSetup, SetupToken, RequiresTwoFactor, AccessToken, TwoFactorToken)` (không lộ refreshToken ra body).
- Action mới:
```
[HttpPost("google/complete-signup")]
public async Task<IResult> CompleteGoogleSignupAsync([FromBody] CompleteGoogleSignupRequest request, CancellationToken ct)
```
  - `CompleteGoogleSignupRequest(string SetupToken, string Password, string ConfirmPassword)` — DTO mới.
  - Xử lý kết quả **giống hệt** `LoginAsync` (set cookie + trả `HttpLoginResponse`).
- Bước 2FA tiếp theo: dùng lại `login/two-factor` — không thêm gì.

## 5. Frontend — `pharma-ui-web`

### 5.1 Package
- `npm i @react-oauth/google`

### 5.2 Provider — `src/main.tsx`
- Bọc app bằng `<GoogleOAuthProvider clientId={import.meta.env.VITE_GOOGLE_CLIENT_ID}>`.

### 5.3 API
- `src/shared/api/endpoints.ts`: thêm
  - `AUTH.LOGIN_GOOGLE: '/authentication/login/google'`
  - `AUTH.GOOGLE_COMPLETE_SIGNUP: '/authentication/google/complete-signup'`
- `src/features/auth/types.ts`: thêm
  - `GoogleLoginRequest { credential: string }`
  - `CompleteGoogleSignupRequest { setupToken: string; password: string; confirmPassword: string }`
  - mở rộng `LoginResult` (hoặc type riêng `GoogleLoginResult`): `requiresPasswordSetup?: boolean; setupToken?: string`
- `src/features/auth/services/authService.ts`: thêm
  - `loginWithGoogle: (data) => api.post<GoogleLoginResult>(API_ENDPOINTS.AUTH.LOGIN_GOOGLE, data)`
  - `completeGoogleSignup: (data) => api.post<LoginResult>(API_ENDPOINTS.AUTH.GOOGLE_COMPLETE_SIGNUP, data)`

### 5.4 Hooks mới
- `src/features/auth/hooks/useGoogleLoginMutation.ts` — `mutationFn: (credential: string) => authService.loginWithGoogle({ credential })`
- `src/features/auth/hooks/useCompleteGoogleSignupMutation.ts` — `mutationFn: (data: CompleteGoogleSignupRequest) => authService.completeGoogleSignup(data)`

### 5.5 UI — `src/features/auth/pages/LoginPage.tsx`
- Thêm step: `type Step = 'credentials' | 'twoFactor' | 'googlePasswordSetup'`.
- State mới: `setupToken`, `googleEmail` (để hiển thị "Đặt mật khẩu cho <email>"), `googlePassword`, `googleConfirmPassword`.
- Trong step `credentials`, dưới nút Login: divider "hoặc" + `<GoogleLogin onSuccess={cred => handleGoogleSuccess(cred.credential)} onError={() => setServerError(tr.errors.loginFailed)} />`.
- `handleGoogleSuccess(credential)`:
  - `const res = await googleLoginMutation.mutateAsync(credential)`
  - `res.requiresPasswordSetup` → lưu `setupToken`, decode email từ JWT `credential` (chỉ để hiển thị) hoặc để trống → `setStep('googlePasswordSetup')`
  - `res.requiresTwoFactor` → `setTwoFactorToken`, `setStep('twoFactor')` — **xem Điểm cần chốt #2** (email cho bước này)
  - `res.accessToken` → `login(accessToken, { email, role })`, `navigate('/home')`
- Step `googlePasswordSetup`: form 2 ô password + confirm (tái dùng `<Input type="password">`), validate min 12 + khớp (giống RegisterPage) → `completeGoogleSignupMutation.mutateAsync({ setupToken, password, confirmPassword })` → nhận `accessToken` → `login(...)` → `navigate('/home')`.
- i18n: thêm vào `src/shared/locales/{vi,en}.ts`:
  - `login.orContinueWith`
  - `login.googlePasswordSetupTitle` / `login.googlePasswordSetupSubtitle`
  - reuse các key password/confirm hiện có nếu có.

## 6. Điểm cần chốt trước khi code

1. ~~**`AuthProvider` persist dạng `int` hay `string`?**~~ → **CHỐT: `string`** (`.HasConversion<string>()`, dễ đọc DB).
2. **Email cho bước 2FA ở nhánh Google** (khi user đã có account + bật 2FA): `HttpLoginResponse` hiện không trả email, FE cần để hiển thị + gọi verify.
   - (a) thêm `Email` vào response 2FA của **cả** `login` và `login/google` (BE đã có sẵn trong `TwoFactorLoginSessionDto`), hoặc
   - (b) FE decode `credential` JWT lấy email client-side (chỉ nhánh Google).
   - Đề xuất (a) — sạch, đồng nhất 2 luồng.
3. **Backfill `is_email_verified = true` cho user hiện có** trong migration `Up()` — làm hay để `false`? Đề xuất làm (họ đã qua OTP).
4. **Unlink Google / quản lý provider trong Settings** — ngoài scope lần này, làm sau. (Có thể thêm `GET /userprofile` trả `authProvider` + `hasGoogleLinked` để FE hiển thị, nhưng để phase sau.)
5. **Rate-limit `login/google` + `google/complete-signup`** — kiểm tra gateway/SharedKernel đã có middleware chưa; nếu chưa thì ghi TODO, không tự dựng trong scope này.

## 7. Thứ tự thực hiện + verify

```
1. Domain: User + AuthProvider/ExternalId/IsEmailVerified (enum AuthProvider) → verify: build pass
2. Persistence config + migration AlterUserTableAddExternalAuth                          → verify: migration apply, DB có 3 cột + index, password KHÔNG đổi
3. IGoogleTokenValidator + impl + GoogleAuthConfiguration + DI                           → verify: build pass; unit test validator với payload giả (mock GoogleJsonWebSignature qua wrapper)
4. Refactor: ILoginResponseFactory, rút helper khỏi Login.Handler                        → verify: test Login cũ (email/password, 2FA, locked) vẫn xanh
5. LoginWithGoogle command + validator + handler                                         → verify: unit test 5 case — new email, auto-link Local, returning Google user, email chưa verified, account locked, 2FA
6. CompleteGoogleSignup command + validator + handler                                    → verify: unit test — session hợp lệ, session hết hạn, email đã tồn tại (race), password không khớp
7. Controller: 2 endpoint + 3 DTO + HttpGoogleLoginResponse                              → verify: gọi thử bằng Scalar với 1 ID token Google thật
8. FE: provider + endpoints + service + 2 hook + types                                   → verify: tsc pass
9. FE: LoginPage — nút Google, step googlePasswordSetup, xử lý 3 kết cục + i18n           → verify: E2E
10. E2E: (a) user mới đặt mật khẩu → /home; (b) user Local auto-link → /home;
    (c) user Google cũ + 2FA → nhập TOTP → /home; (d) login lại bằng email/password
    của user vừa tạo ở (a) → /home                                                       → verify: cả 4 vào được /home
```

## 8. File thay đổi (dự kiến)

**Backend — mới:**
- `Application/Features/Authentication/Commands/LoginWithGoogle.cs`
- `Application/Features/Authentication/Commands/CompleteGoogleSignup.cs`
- `Application/Features/Authentication/DTOs/GoogleLoginRequest.cs`
- `Application/Features/Authentication/DTOs/CompleteGoogleSignupRequest.cs`
- `Application/Features/Authentication/DTOs/GoogleLoginResponse.cs`
- `Application/Features/Authentication/DTOs/GoogleSignupSessionDto.cs`
- `Application/Services/IGoogleTokenValidator.cs` (+ `GoogleUserInfo`)
- `Application/Services/ILoginResponseFactory.cs` (+ impl `LoginResponseFactory.cs`)
- `Domain/Enums/AuthProvider.cs`
- `Infrastructure/Services/GoogleTokenValidator.cs`
- `Infrastructure/Configurations/GoogleAuthConfiguration.cs`
- `Infrastructure/Migrations/*_AlterUserTableAddExternalAuth.cs`

**Backend — sửa:**
- `Domain/Entities/User.cs` (thêm field + method; **không** đổi `Password`)
- `Infrastructure/Persistence/Configurations/UserConfiguration.cs`
- `Infrastructure/DependencyInjection.cs`
- `Application/DependencyInjection.cs` (đăng ký `ILoginResponseFactory` nếu để ở Application)
- `Application/Constant.cs` (cache key + expiration)
- `Application/Features/Authentication/Commands/Login.cs` (rút 2 helper sang factory)
- `Application/Features/Authentication/DTOs/LoginResponse.cs` (thêm `Email?` nếu chốt 6.2a)
- `API/Controllers/AuthenticationController.cs`
- `Infrastructure/Pharma.Identity.Infrastructure.csproj`

**Frontend — mới:**
- `src/features/auth/hooks/useGoogleLoginMutation.ts`
- `src/features/auth/hooks/useCompleteGoogleSignupMutation.ts`

**Frontend — sửa:**
- `src/main.tsx`
- `src/shared/api/endpoints.ts`
- `src/features/auth/types.ts`
- `src/features/auth/services/authService.ts`
- `src/features/auth/pages/LoginPage.tsx`
- `src/shared/locales/vi.ts`, `src/shared/locales/en.ts`
- `pharma-ui-web/package.json`
- `pharma-ui-web/.env` (+ example)

## 9. Sequence diagram

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant FE as pharma-ui-web<br/>(LoginPage)
    participant GIS as Google Identity<br/>Services (browser SDK)
    participant G as Google OAuth servers
    participant API as identity-service<br/>AuthenticationController
    participant MH as LoginWithGoogle /<br/>CompleteGoogleSignup Handler
    participant GV as IGoogleTokenValidator
    participant LF as ILoginResponseFactory
    participant DB as Postgres (user)
    participant R as Redis

    U->>FE: Click "Sign in with Google"
    FE->>GIS: <GoogleLogin>, user chọn account
    GIS->>G: xác thực
    G-->>GIS: ID token (JWT: sub, email, email_verified, name)
    GIS-->>FE: onSuccess({ credential })
    FE->>API: POST /authentication/login/google { credential }
    API->>MH: LoginWithGoogle.Command
    MH->>GV: ValidateAsync(credential)
    GV->>G: JWKS (có cache)
    G-->>GV: khoá công khai
    GV-->>MH: GoogleUserInfo(sub, email, emailVerified, name)

    alt email_verified == false
        MH-->>API: BadRequest("Google email not verified")
        API-->>FE: 400 → hiển thị lỗi
    else email_verified == true
        MH->>DB: SELECT user WHERE external_id = sub
        DB-->>MH: null
        MH->>DB: SELECT user WHERE email = email
        DB-->>MH: userLocal | null

        alt user Local tồn tại (auto-link)
            MH->>DB: UPDATE user SET external_id = sub
            Note over MH: đi tiếp xuống nhánh "user sẵn sàng"
        else chưa có user  →  LUỒNG ĐẶT MẬT KHẨU
            MH->>R: SET google-signup-session:{setupToken} = {email, sub, name}  TTL 15m
            MH-->>API: { requiresPasswordSetup: true, setupToken }
            API-->>FE: 200
            FE-->>U: form "Đặt mật khẩu cho <email>"
            U->>FE: nhập password + confirm (>= 12 ký tự)
            FE->>API: POST /authentication/google/complete-signup { setupToken, password, confirmPassword }
            API->>MH: CompleteGoogleSignup.Command
            MH->>R: GET google-signup-session:{setupToken}
            R-->>MH: {email, sub, name}
            MH->>DB: re-check email/external_id chưa tồn tại
            MH->>DB: INSERT user (password = hash, auth_provider = Google, external_id = sub, is_email_verified = true)
            MH->>R: DEL google-signup-session:{setupToken}
            MH->>LF: IssueTokensAsync(user)
            LF->>R: SET refresh-token:{userId}:{jti}  TTL
            LF-->>MH: LoginResponse(accessToken, refreshToken)
            MH-->>API: 200
            API->>API: Set-Cookie refreshToken (httpOnly, Secure, SameSite=Strict)
            API-->>FE: 200 { accessToken }
            FE->>FE: authStorageService.setAuthData(accessToken, user)
            FE-->>U: navigate('/home')
        end

        Note over MH,DB: nhánh "user sẵn sàng" (auto-link hoặc user Google cũ)
        alt user.IsAccountLocked
            MH-->>API: BadRequest("Account is locked") → 400
        else user.IsTwoFactorEnabled
            MH->>LF: RequireTwoFactorAsync(user)
            LF->>R: SET two-factor-session:{twoFactorToken} = {userId, email}  TTL
            LF-->>MH: twoFactorToken
            MH-->>API: { requiresTwoFactor: true, twoFactorToken }
            API-->>FE: 200
            FE-->>U: bước nhập mã TOTP
            U->>FE: nhập 6 số
            FE->>API: POST /authentication/login/two-factor { twoFactorToken, code }
            Note over API: endpoint sẵn có, không đổi
            API-->>FE: 200 { accessToken } + Set-Cookie refreshToken
            FE-->>U: navigate('/home')
        else không 2FA
            MH->>LF: IssueTokensAsync(user)
            LF->>R: SET refresh-token:{userId}:{jti}  TTL
            LF->>DB: user.RecordSuccessfulLogin()
            LF-->>MH: LoginResponse(accessToken, refreshToken)
            MH-->>API: 200
            API->>API: Set-Cookie refreshToken
            API-->>FE: 200 { accessToken }
            FE-->>U: navigate('/home')
        end
    end
```

## 10. Flow diagram — logic quyết định

```mermaid
flowchart TD
    A[POST /login/google — nhận credential] --> B{Validate ID token<br/>chữ ký + aud + iss + exp}
    B -- không hợp lệ --> B1[400 Invalid Google token]
    B -- hợp lệ --> C{email_verified == true?}
    C -- không --> C1[400 Google email not verified]
    C -- có --> D{user theo<br/>ExternalId == sub?}
    D -- có --> READY
    D -- không --> E{user theo Email?}
    E -- có --> F[Auto-link: user.LinkGoogle sub<br/>UPDATE external_id] --> READY
    E -- không --> S1[Cache GoogleSignupSession setupToken<br/>TTL 15m]
    S1 --> S2[200 requiresPasswordSetup + setupToken]
    S2 --> S3[FE: form đặt mật khẩu]
    S3 --> S4[POST /google/complete-signup<br/>setupToken + password + confirm]
    S4 --> S5{Session còn hạn?}
    S5 -- không --> S5N[400 Session expired — login Google lại]
    S5 -- có --> S6{Email/ExternalId đã tồn tại?<br/>race check}
    S6 -- có --> S6Y[400 Account already exists]
    S6 -- không --> S7[INSERT user<br/>password = hash, provider = Google<br/>external_id = sub, email_verified = true]
    S7 --> ISSUE

    READY{IsAccountLocked?}
    READY -- có --> R1[400 Account is locked]
    READY -- không --> TFA{IsTwoFactorEnabled?}
    TFA -- có --> T1[Cache 2FA session<br/>200 requiresTwoFactor + twoFactorToken]
    T1 --> T2[FE: nhập TOTP<br/>POST /login/two-factor — endpoint cũ]
    T2 --> ISSUE
    TFA -- không --> ISSUE

    ISSUE[Sinh JWT access + refresh<br/>cache refresh token<br/>RecordSuccessfulLogin<br/>publish UserLoggedInSucceededEvent]
    ISSUE --> DONE[200 accessToken<br/>+ Set-Cookie refreshToken httpOnly<br/>FE lưu token → /home]
```

## 11. Rủi ro & lưu ý bảo mật

- BE **bắt buộc** verify `aud == GOOGLE_CLIENT_ID` và `iss ∈ {accounts.google.com, https://accounts.google.com}`. `GoogleJsonWebSignature.ValidateAsync` với `Audience` lo phần này + chữ ký + `exp`.
- Chỉ auto-link / tạo user khi `email_verified == true`.
- Google `sub` là khoá bất biến — match `sub` trước; filtered unique index chống trùng.
- `setupToken`: random opaque (`Guid("N")`), single-use, TTL ngắn, xoá ngay sau khi tạo user thành công.
- `complete-signup` phải re-check email/external_id chưa tồn tại (chống double-submit / race với luồng đăng ký OTP cùng email).
- Không log `credential` hay `setupToken`.
- Rate-limit `login/google` + `google/complete-signup` (xem Điểm cần chốt #5).
- `GoogleTokenValidator` gọi ra ngoài lấy JWKS — thư viện tự cache; đảm bảo timeout hợp lý.
- Password do user đặt ở `complete-signup` đi qua đúng `IHasher` (BCrypt) như `Register`.
```
