# Frontend Refactor Plan — TanStack Query + Chat UI

> **Repo:** `pharma-ui-web` (React 19.2, Vite 7, React Router 7.13, Tailwind 4, TypeScript 5.9)
> **Mục tiêu:** (A) Refactor toàn bộ data-fetching sang TanStack Query theo best practice. (B) Redesign khối reasoning của Chat UI theo phong cách Claude (phần thuần frontend).
> **Nguyên tắc:** Incremental — mỗi phase ship độc lập, verify được, không big-bang rewrite.

---

## 0. Bối cảnh — thực trạng hiện tại (đã verify từ code)

| Khía cạnh | Hiện tại | Vấn đề |
|-----------|----------|--------|
| Fetch layer | Singleton service class wrap axios (`userService`, `documentService`, `conversationService`...) | OK — giữ lại làm transport layer |
| State layer | Custom hook `useState/useEffect` thủ công | Loading/error/refetch viết tay lặp lại khắp nơi |
| Cache/dedup | Không có | `getProfile` gọi trùng ở `ProtectedLayout` + `usePersonalInfo` |
| Pagination | `useConversationList` tự quản `pageRef`/`loadingRef` | Phức tạp, dễ lỗi off-by-one |
| Share state | `ConversationListContext` (workaround để `AppLayout` + `ChatPage` share list + refresh) | TanStack cache global thay thế hoàn toàn → **xoá được context này** |
| Polling | Không có | Document status (Processing→Completed) phải F5 tay |
| Envelope | `ApiResponse<T> { value, isSuccess, statusCode, errors }` | Phải unwrap `.value` thủ công mọi nơi |
| SSE streaming | `fetch` + `getReader()` trong `conversationService.streamMessage` | Nằm **ngoài** TanStack Query (stream, không phải req/res) |

### Ranh giới quan trọng: Server state vs Client state
- **Server state** (data từ API) → TanStack Query quản lý: profile, conversations, documents, login history, drug classes.
- **Client/UI state** (không đến từ server) → **giữ nguyên** Context/useState: JWT token (`AuthContext`), i18n locale (`I18nContext`), sidebar open/collapsed, form input, chat streaming buffer.
- TanStack Query **KHÔNG** thay thế axios (transport) hay React Context (client state) — nó chỉ quản cache/lifecycle của server state.

---

## PHẦN A — TanStack Query Refactor

### Phase 0 — Nền tảng (setup + conventions)

**0.1 Cài package**
```
npm i @tanstack/react-query
npm i -D @tanstack/react-query-devtools
```

**0.2 `src/shared/api/queryClient.ts`** — QueryClient với defaults hợp lý
```ts
import { QueryClient } from '@tanstack/react-query';

export const queryClient = new QueryClient({
    defaultOptions: {
        queries: {
            staleTime: 60_000,           // 1 phút — data coi là fresh, không refetch thừa
            gcTime: 5 * 60_000,          // giữ cache 5 phút sau khi unmount
            retry: 1,                    // 401/403 không nên retry nhiều (interceptor lo refresh)
            refetchOnWindowFocus: false, // pharma app nội bộ — tránh refetch mỗi lần focus
        },
    },
});
```

**0.3 Wrap provider trong `src/main.tsx`** (ngoài cùng, trên các provider hiện có)
```tsx
<QueryClientProvider client={queryClient}>
    <I18nProvider>
        <AuthProvider>
            <App />
        </AuthProvider>
    </I18nProvider>
    <ReactQueryDevtools initialIsOpen={false} />
</QueryClientProvider>
```

**0.4 `src/shared/api/queryKeys.ts`** — query key factory (hierarchical, type-safe)
```ts
export const queryKeys = {
    user: {
        profile: ['user', 'profile'] as const,
        loginHistory: (page: number) => ['user', 'loginHistory', page] as const,
    },
    conversations: {
        all: ['conversations'] as const,
        list: ['conversations', 'list'] as const,
        detail: (id: string) => ['conversations', 'detail', id] as const,
    },
    documents: {
        all: ['documents'] as const,
        list: (filters?: { drugName?: string; drugClassId?: string }) =>
            ['documents', 'list', filters ?? {}] as const,
        drugClasses: ['documents', 'drugClasses'] as const,
    },
} as const;
```
> **Best practice:** không hard-code array key rải rác. Mọi `useQuery`/`invalidateQueries` tham chiếu factory này → refactor an toàn, tránh typo key làm cache miss.

**0.5 `src/shared/api/unwrap.ts`** — helper bóc envelope + biến `isSuccess:false` thành error
```ts
import type { ApiResponse } from '@/features/user/services/userService';

export function unwrap<T>(res: ApiResponse<T>): T {
    if (!res.isSuccess) throw new Error(Object.values(res.errors ?? {}).flat().join(', ') || 'Request failed');
    return res.value;
}
```
> **Best practice:** query function nên `throw` khi lỗi để TanStack Query đưa vào `error` state — không nuốt lỗi rồi return null.

**Verify Phase 0:** App chạy bình thường, React Query Devtools hiện ở góc màn hình, chưa có query nào (chưa migrate).

---

### Phase 1 — Feature `user` (rủi ro thấp nhất, làm mẫu)

**Mục tiêu:** thay `usePersonalInfo` (fetch thủ công) + fetch trùng ở `ProtectedLayout`.

**1.1 `src/features/user/hooks/useProfileQuery.ts`**
```ts
export function useProfileQuery() {
    return useQuery({
        queryKey: queryKeys.user.profile,
        queryFn: async () => unwrap(await userService.getProfile()),
    });
}
```

**1.2 `src/features/user/hooks/useUpdateProfileMutation.ts`**
```ts
export function useUpdateProfileMutation() {
    const qc = useQueryClient();
    return useMutation({
        mutationFn: (data: UpdateProfileRequest) => userService.updateProfile(data).then(unwrap),
        onSuccess: (updated) => {
            qc.setQueryData(queryKeys.user.profile, updated); // cập nhật cache ngay, khỏi refetch
        },
    });
}
```

**1.3 Refactor**
- `usePersonalInfo` → tách: server data lấy từ `useProfileQuery`, mutation từ `useUpdateProfileMutation`; giữ lại chỉ UI state (`isEditing`, `editData`) bằng `useState`.
- `ProtectedLayout` + `AuthProvider`: bỏ fetch profile thủ công, dùng `useProfileQuery` (giờ deduped — 2 component cùng key = 1 request).
- Login history → `useLoginHistoryQuery(page)` (queryKey đổi theo `page` → tự refetch khi đổi trang).

> **Best practice:** KHÔNG mirror data query vào `useState` rồi `setState` trong `useEffect`. Đọc thẳng `data` từ query. Loading/error lấy từ `isPending`/`isError`, không tự quản flag.

**Verify Phase 1:** Profile load đúng, sửa tên → cache update tức thì không cần F5; mở Network thấy `/userprofile` chỉ gọi **1 lần** dù `ProtectedLayout` + trang profile cùng cần.

---

### Phase 2 — Feature `documents` (thêm polling — giá trị cao)

**2.1 `useDrugDocumentsQuery`** — với polling khi có doc đang xử lý
```ts
export function useDrugDocumentsQuery(filters?: { drugName?: string; drugClassId?: string }) {
    return useQuery({
        queryKey: queryKeys.documents.list(filters),
        queryFn: async () => unwrap(await documentService.getDrugDocuments(filters)),
        refetchInterval: (query) => {
            const groups = query.state.data;
            if (!groups) return false;
            const anyPending = Object.values(groups).flat()
                .some(d => d.status === 'Pending' || d.status === 'Processing');
            return anyPending ? 3000 : false; // đang xử lý → poll 3s; xong → dừng
        },
    });
}
```
> **Tính năng MỚI** so với hiện tại: status tự cập nhật realtime (Processing→Completed) mà không cần F5. Đây là điểm TanStack Query toả sáng.

**2.2 `useDrugClassesQuery`** (dùng ở upload form).
**2.3 `useUploadDocumentMutation`** — `onSuccess` → `qc.invalidateQueries({ queryKey: queryKeys.documents.all })` để list tự refresh + bắt đầu poll doc mới.

**2.4 Refactor `DocumentManagePage`:** bỏ toàn bộ `useState`/`useEffect` fetch, chỉ giữ UI state `expandedKeys`.

**Verify Phase 2:** Upload PDF → quay lại list thấy status `Pending` → tự đổi `Processing` → `Completed` mà không thao tác gì.

---

### Phase 3 — Feature `conversations` list (xoá `ConversationListContext`)

**3.1 `useConversationsInfiniteQuery`** thay toàn bộ `useConversationList` thủ công
```ts
export function useConversationsInfiniteQuery() {
    return useInfiniteQuery({
        queryKey: queryKeys.conversations.list,
        queryFn: ({ pageParam }) => conversationService.getConversations(pageParam),
        initialPageParam: 1,
        getNextPageParam: (lastPage, allPages) =>
            lastPage.hasNextPage ? allPages.length + 1 : undefined,
    });
}
```

**3.2 XOÁ `ConversationListContext.tsx`** — cache TanStack là global, `AppLayout` và `ChatPage` chỉ cần gọi cùng hook/queryKey. Việc "refresh sau khi tạo conversation" đổi thành `qc.invalidateQueries({ queryKey: queryKeys.conversations.list })`.

> **Best practice:** đây là ví dụ điển hình — TanStack Query loại bỏ nhu cầu tạo Context để share server state. Context chỉ nên dùng cho client state (auth, theme, i18n).

**Verify Phase 3:** Sidebar list load + infinite scroll hoạt động; tạo conversation mới → list tự thêm; highlight active đúng.

---

### Phase 4 — Feature `conversations` detail + đồng bộ streaming

**4.1 `useConversationDetailQuery(id)`** thay fetch trong `useEffect` của `ChatPage`.
```ts
export function useConversationDetailQuery(id: string | undefined) {
    return useQuery({
        queryKey: queryKeys.conversations.detail(id!),
        queryFn: () => conversationService.getConversationDetail(id!),
        enabled: !!id, // không fetch khi chưa có id (chat mới)
    });
}
```

**4.2 Streaming vẫn nằm ngoài TanStack Query** (SSE stream). Sau khi stream xong (`STREAM_DONE`):
- Conversation mới → `qc.invalidateQueries({ queryKey: queryKeys.conversations.list })` (title vừa gen).
- Đồng bộ detail cache: `qc.setQueryData(queryKeys.conversations.detail(id), ...)` append message vừa stream, HOẶC `invalidateQueries` detail để load lại từ server.

> **Best practice:** streaming/websocket/SSE là "imperative side-channel" — không ép vào `useQuery`. Dùng nó để **cập nhật cache** qua `setQueryData`/`invalidateQueries`, giữ 1 nguồn sự thật (cache) cho UI.

**Verify Phase 4:** Mở conversation cũ → load đúng lịch sử (từ cache nếu vừa xem); chat xong → message persist sau khi F5.

---

### Phase 5 — Feature `auth` mutations

`useLoginMutation`, `useRegisterMutation`, `useValidateOtpMutation`, `useResendOtpMutation`, `useTwoFactor*`.
- `onSuccess` → set token vào `AuthContext` (client state — vẫn ở Context), navigate.
- `onError` → toast (sonner).
- **Token KHÔNG vào TanStack Query** — đó là client state. Chỉ dùng `useMutation` cho lifecycle (isPending disable nút, error hiển thị).

**Verify Phase 5:** Login/register/OTP/2FA hoạt động, nút disable khi `isPending`, lỗi hiện toast.

---

## PHẦN B — Chat UI Redesign (Fix #2, phần thuần frontend "nhóm a")

> **Phạm vi:** chỉ phần frontend đã có sẵn data. Card "search results" + citation chip (nhóm b) cần backend đẩy source metadata qua SSE → **tách thành plan riêng, ngoài phạm vi này**.

### Phase 6 — Reasoning Timeline

**Vấn đề hiện tại:** toàn bộ `thinking` bị nối thành 1 chuỗi trong 1 `<details>` duy nhất. Claude render thành **timeline dọc nhiều bước**, mỗi bước có icon riêng (thinking = đồng hồ, tool = globe/search, done = tick).

**6.1 Đổi mô hình state của assistant message**
Hiện tại: `ChatMessage { role, content, thinking? }` — `thinking` là 1 string phẳng.
Đổi thành mảng step:
```ts
type ReasoningStep =
    | { kind: 'thinking'; text: string }
    | { kind: 'tool'; toolName: string; status: 'running' | 'done' }
    | { kind: 'done' };

interface ChatMessage {
    role: 'user' | 'assistant';
    content: string;
    steps?: ReasoningStep[];
}
```
Reducer: `APPEND_THINKING` → append/nối vào step `thinking` cuối; `TOOL_USE` → push step `tool` (`running`); `TOOL_DONE` → đổi step tool cuối sang `done` + push step `done`.

**6.2 Component `ReasoningTimeline`** — render mảng `steps` thành timeline dọc:
- Mỗi step 1 dòng: icon (theo `kind`) + label + (nếu `thinking`) nội dung markdown gập được.
- Đường nối dọc giữa các icon (giống ảnh Claude).
- Khi đang stream: step cuối có spinner; xong: tick "Done".

**6.3 Giữ các fix đã có:** `prose-pre:whitespace-pre-wrap prose-pre:break-words` cho phần thinking (đã fix bug tràn chữ), typography `prose-sm`.

**6.4 (Cân nhắc) Bỏ ReactMarkdown cho riêng khối thinking** — reasoning dump không phải markdown chuẩn (4-space indent bị parse nhầm thành code block). Có thể render plain text `whitespace-pre-wrap` cho thinking, chỉ giữ ReactMarkdown cho câu trả lời chính. Quyết định khi implement.

**Verify Phase 6:** Chat 1 câu cần tool → thấy timeline: "Thinking" → "Searching search_drug" (spinner) → "Done", typography sạch, không tràn chữ.

---

## Nguyên tắc & Best Practices (áp dụng xuyên suốt)

1. **Services = transport, hooks = state.** Giữ service class (axios) làm fetcher; build `useXxxQuery`/`useXxxMutation` lên trên. Không xoá axios/interceptor.
2. **Query key từ factory** (`queryKeys.ts`) — không hard-code array rải rác.
3. **queryKey là dependency** — param (id, page, filter) nằm trong key → đổi param tự refetch, không cần `useEffect`.
4. **Không mirror server data vào `useState`.** Đọc thẳng `data`; loading/error từ `isPending`/`isError`.
5. **Mutation → invalidate/setQueryData**, không refetch thủ công.
6. **`enabled`** cho query phụ thuộc điều kiện (vd detail chỉ chạy khi có `id`).
7. **SSE/streaming ngoài TanStack Query** — dùng để cập nhật cache, không ép vào `useQuery`.
8. **Client state ở Context/useState** (token, i18n, UI toggle); **server state ở TanStack Query**. Không lẫn lộn.
9. **`throw` trong queryFn** khi lỗi (qua `unwrap`) — để error state hoạt động.
10. **Devtools bật ở dev** để soi cache/refetch khi debug.

---

## Thứ tự thực thi & tính ship-độc-lập

| Phase | Nội dung | Ship độc lập? | Verify |
|-------|----------|:---:|--------|
| 0 | Setup QueryClient + keys + unwrap + devtools | ✅ | App chạy, devtools hiện |
| 1 | `user`: profile query + update mutation | ✅ | Profile load/edit, hết double-fetch |
| 2 | `documents`: query + **polling** + upload mutation | ✅ | Status tự cập nhật |
| 3 | `conversations` list: infiniteQuery, **xoá Context** | ✅ | Sidebar list + infinite scroll |
| 4 | `conversations` detail + sync streaming→cache | ✅ | Conv cũ load, message persist |
| 5 | `auth` mutations | ✅ | Login/register/OTP/2FA |
| 6 | Chat UI reasoning timeline | ✅ | Timeline hiển thị đúng |
| 7 | Citation chip + source card (full-stack) | ✅ | Chip nguồn hiện dưới câu trả lời |
| 8 | Swap model Gemma → Claude API (backend) | ✅ | Câu trả lời chất lượng Claude |

**Đề xuất thứ tự:** 0 → 1 (làm mẫu, rủi ro thấp) → 2 (giá trị cao: polling) → 3 → 4 (xoá workaround Context) → 5 → 6 (UI). Mỗi phase là 1 PR riêng, review/verify độc lập.

**Phase 7 và 8 là full-stack (đụng cả backend), tách khỏi phần TanStack thuần frontend.** Ưu tiên **Phase 8 trước Phase 7** nếu mục tiêu là chất lượng — đây là đòn bẩy lớn nhất (xem lưu ý cuối Phase 8).

---

## PHẦN C — Full-stack (backend + frontend)

> **Đã verify với code backend thực tế** (`pharma-ai-assistant-service`), không phải giả định.

### Phase 7 — Citation chip + Source card

**Mục tiêu:** hiển thị chip nguồn (tên thuốc, file PDF) dưới câu trả lời — giống citation của Claude.ai. Data đã có sẵn ở backend, chỉ chưa đẩy ra frontend dạng structured.

**7.1 Backend — điểm mấu chốt đã verify:**
- `StreamEvent` (`Domain/Ai/StreamEvent.cs`) đã dùng `[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]` — **thêm 1 derived type mới tự động serialize**, không cần đụng SSE serializer ở `ConversationController`.
- SSE **đã** emit event `tool_result` (`ToolResultEvent`), nhưng frontend `conversationService.streamMessage` **đang bỏ qua** (chỉ handle `text`/`thinking`/`tool_use`/`done`).
- `SearchDrugTool.ExecuteAsync` hiện **ghép `SearchResult[]` thành 1 string rồi vứt bỏ structured data** (`DrugName`/`FileName`/`Score`). Cần giữ lại structured để đẩy ra frontend.

**7.2 Backend — thay đổi:**
```
Domain/Ai/StreamEvent.cs         → thêm [JsonDerivedType(typeof(SourcesEvent), "sources")]
                                    record SourcesEvent(IReadOnlyList<Source> Sources) : StreamEvent
                                    record Source(string DrugName, string FileName, float Score)
Application/Models/ToolExecutionResult.cs → thêm optional field IReadOnlyList<Source>? Sources = null
SearchDrugTool.cs                → trả structured results kèm string Output (string vẫn feed cho LLM)
AgentRunner.cs                   → khi tool result có Sources, yield thêm SourcesEvent
```
> **Best practice:** giữ `ToolResultBlock.Content` là string (LLM cần đọc để suy luận); source metadata đi kênh riêng (`SourcesEvent`) — không nhồi JSON vào content khiến LLM parse nhầm.

**7.3 Frontend:**
- `conversationService.streamMessage` → thêm `onSources?: (sources: Source[]) => void`, xử lý `evt.type === 'sources'`.
- `ChatState`/reducer → lưu `sources?: Source[]` trên assistant message.
- Component `SourceChips` → render dưới câu trả lời: mỗi chip `{DrugName} — {FileName}` (score ẩn hoặc tooltip).

**Verify Phase 7:** hỏi câu cần RAG → sau câu trả lời hiện các chip nguồn (tên thuốc + file PDF đã index), không còn im lặng về nguồn.

**Lưu ý phạm vi:** đây **không phải** web-search citation như Claude.ai (nguồn ngoài internet) — mà là citation từ **RAG nội bộ** (PDF đã index trong Qdrant). Đúng nhu cầu pharma, nhưng khác bản chất web-search.

---

### Phase 8 — Swap model Gemma → Claude API (`ILlmAdapter`)

**Mục tiêu:** trỏ `ILlmAdapter` sang Anthropic API thay vì Ollama/Gemma — đòn bẩy chất lượng lớn nhất (đã kiểm chứng khi test bằng Claude Sonnet). **Chỉ đụng backend, không đụng repo UI này.**

**8.1 Kiến trúc — thuận lợi & rủi ro (đã verify):**
- ✅ `ILlmAdapter` (`Application/Services/ILlmAdapter.cs`) contract sạch: `ChatAsync` + `StreamAsync(IList<LlmMessage>, ChatOptions, ct)`. Chỉ cần thêm 1 implementation mới, DI swap.
- ⚠️ **Rủi ro chính:** `OllamaLlmAdapter.BuildMessages` đang **flatten về text-only** (`m.Content.OfType<TextBlock>().FirstOrDefault()`) — **vứt bỏ `ToolUseBlock`/`ToolResultBlock`**. Ollama loop đơn giản chịu được, nhưng **Anthropic API yêu cầu cấu trúc `tool_use`/`tool_result` đầy đủ** cho multi-turn tool use (mỗi `tool_use` phải có `tool_result` khớp `tool_use_id` ở turn kế). `ClaudeLlmAdapter` **phải map đầy đủ ContentBlock**, không được flatten.

**8.2 NuGet + client:**
```
dotnet add package Anthropic     # SDK C# chính thức của Anthropic
```
```csharp
// DI (DependencyInjection.cs) — region "LLM Provider"
var provider = Environment.GetEnvironmentVariable("LLM_PROVIDER") ?? "ollama";
if (provider == "claude")
{
    services.AddSingleton(_ => new AnthropicClient { ApiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY") });
    services.AddScoped<ILlmAdapter, ClaudeLlmAdapter>();   // giữ nguyên IAgentRunner/ToolExecutor/tools
}
else
{
    services.AddHttpClient<ILlmAdapter, OllamaLlmAdapter>(/* như hiện tại */);
}
```
> Ollama đang đăng ký qua `AddHttpClient<ILlmAdapter, OllamaLlmAdapter>` — nhánh `claude` không cần HttpClient (SDK tự quản), đăng ký `AddScoped` riêng.

**8.3 `ClaudeLlmAdapter : ILlmAdapter` — mapping (dùng namespace `Anthropic.Models.Messages`):**

| Khái niệm nội bộ | Anthropic C# SDK |
|---|---|
| `StreamAsync` | `client.Messages.CreateStreaming(params)` → `await foreach (RawMessageStreamEvent e in ...)` |
| Text delta | `e.TryPickContentBlockDelta(out d) && d.Delta.TryPickText(out t)` → yield `TextChunk(t.Text)` |
| Thinking | adaptive thinking → thinking delta → yield `ThinkingChunk` |
| Tool call | content block `ToolUseBlock` → yield `ToolUseEvent` |
| `LlmMessage`/`ContentBlock` → request | map **đầy đủ**: `TextBlockParam`, `ToolUseBlockParam{ID,Name,Input}`, `ToolResultBlockParam{ToolUseID,Content}` — KHÔNG flatten |
| Tools (`IToolDefinition.InputSchema` JsonObject) | `Tool { Name, Description, InputSchema }` |

**8.4 Model + config:**
```
ANTHROPIC_API_KEY=sk-ant-...
LLM_MODEL=claude-sonnet-5      # bản đã test, thấy "gấp ngàn lần" Gemma
```
- **Model ID chuẩn (verify từ claude-api skill, KHÔNG thêm hậu tố ngày):**
  - `claude-sonnet-5` — $3/$15 /1M token (giá intro $2/$10 đến 2026-08-31). **Khuyến nghị cho pharma chatbot** (cân bằng chất lượng/chi phí, đúng bản đã test).
  - `claude-opus-4-8` — $5/$25, chất lượng cao nhất, nếu cần.
  - `claude-haiku-4-5` — $1/$5, rẻ nhất cho tác vụ đơn giản.
- **Thinking:** Sonnet 5 / Opus 4.8 dùng **adaptive thinking** (`new ThinkingConfigAdaptive { Display = Display.Summarized }`) — **KHÔNG** dùng `budget_tokens` (đã bỏ, gửi vào bị **400**). `Display = Summarized` để stream reasoning ra khối "Thinking" của UI; mặc định `omitted` (text rỗng).
- `max_tokens` để dạng streaming (đã stream sẵn) — an toàn tới 128K.

**8.5 Điểm KHÔNG cần đổi:** `IAgentRunner`, `IToolExecutor`, `ToolRegistry`, `SearchDrugTool`/`ListDrugClassesTool`, toàn bộ RAG/Qdrant, SSE controller, frontend — tất cả nằm sau abstraction `ILlmAdapter`, không biết model là gì. Đây chính là lợi ích của thiết kế adapter ban đầu.

**Verify Phase 8:** đặt `LLM_PROVIDER=claude` → hỏi lại đúng câu "paracetamol tiêu chảy" → so sánh chất lượng + độ ổn định (không lặp tool call 5+ lần như Gemma). Đổi lại `LLM_PROVIDER=ollama` → vẫn chạy Gemma bình thường (swap 2 chiều được).

**Trade-off phải nói rõ với stakeholder:**
- Gemma/Ollama local: **miễn phí**, chạy máy riêng, nhưng chất lượng thấp + hay lặp (đã thấy).
- Claude API: **tốn tiền theo token**, cần `ANTHROPIC_API_KEY`, nhưng chất lượng vượt trội + kỷ luật tool-use tốt. Với chatbot pharma (tư vấn thuốc — sai là nguy hiểm), đây là đánh đổi đáng cân nhắc nghiêm túc.

> **Đây là đòn bẩy chất lượng lớn nhất trong cả plan.** Phase 0–7 làm UI/UX đẹp và code sạch hơn, nhưng **không** cải thiện chất lượng câu trả lời — chất lượng nằm ở model (Phase 8). Nếu chỉ được chọn 1 phase, chọn Phase 8.
