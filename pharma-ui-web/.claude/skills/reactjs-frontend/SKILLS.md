---
name: react-frontend
description: >
  Expert React + TypeScript frontend skill for pharma-ui-web. Use this skill for ANY task
  involving React, TypeScript, Tailwind CSS, React Router, Axios, or frontend architecture.
  Triggers on: writing components, hooks, forms, data fetching, state management, Tailwind
  styling, TypeScript types/generics, API integration, streaming (SSE/fetch), performance
  optimization, code review, refactoring, or folder structure.
---

# React + TypeScript Frontend Skill — pharma-ui-web

## Stack

| Concern | Library |
|---|---|
| UI | React 19, TypeScript 5 strict |
| Styling | Tailwind CSS v4, `@tailwindcss/typography` |
| Routing | React Router v7 |
| HTTP | Axios (custom instances per service) |
| Toasts | Sonner |
| Markdown | react-markdown + remark-gfm |
| State | `useState` / `useReducer` / React Context |
| Streaming | native `fetch` + `ReadableStream` |
| Build | Vite 7, path alias `@/` → `src/` |

**Not used:** Zustand, Redux, TanStack Query, KendoReact.

---

## Project Structure

```
src/
├── features/                   # Vertical slices — one folder per domain
│   ├── auth/
│   │   ├── pages/              # LoginPage, RegisterPage, ValidateEmailOtp
│   │   ├── hooks/              # useTwoFactorSetup
│   │   ├── services/           # authService, twoFactorService
│   │   ├── types.ts
│   │   └── index.ts            # public API — only export what's needed outside
│   ├── conversation/
│   │   ├── pages/              # ChatPage
│   │   ├── components/         # ChatInput, MessageBubble, ThinkingBlock
│   │   ├── hooks/              # useConversationList
│   │   ├── services/           # conversationService (SSE streaming)
│   │   ├── types.ts
│   │   └── index.ts
│   ├── documents/
│   │   ├── pages/              # DocumentManagePage, DocumentUploadPage
│   │   ├── services/           # documentService
│   │   └── index.ts
│   └── user/
│       ├── pages/              # PersonalInfoPage, LoginHistoryPage, TwoFactorSetupPage
│       ├── components/         # ProfileCard, PersonalInfoForm, InfoRow ...
│       ├── hooks/              # usePersonalInfo
│       ├── services/           # userService
│       ├── types.ts
│       └── index.ts
│
├── shared/                     # Cross-feature code only
│   ├── api/                    # axios instances + interceptors + endpoints
│   ├── components/
│   │   ├── ui/                 # Button, Input, Card, Alert, Badge ...
│   │   └── layout/             # AppLayout, ProtectedRoute, ProtectedLayout
│   ├── constants/
│   ├── contexts/               # AuthContext/Provider, I18nContext/Provider
│   ├── hooks/                  # useAuth, useTranslation
│   ├── locales/                # en.ts, vi.ts, i18n.ts
│   ├── services/               # authStorage.service, healthService
│   └── utils/                  # date.ts, storage.ts
│
├── pages/                      # Thin route-level shells (import from features)
│   └── NotFoundPage.tsx
├── routes/
│   └── AppRoutes.tsx
├── App.tsx
├── main.tsx
└── index.css
```

### Dependency rule

```
features/X  →  shared/      ✅
features/X  →  features/Y   ❌  cross-feature import — lift to shared/ instead
shared/     →  features/    ❌  shared must not depend on features
pages/      →  features/    ✅
pages/      →  shared/      ✅
```

---

## TypeScript Patterns

### Types — define explicit interfaces, no `any`

```typescript
// features/conversation/types.ts
export interface ChatMessage {
    role: 'user' | 'assistant';
    content: string;
    thinking?: string;
}

export interface ConversationSummary {
    conversationId: string;
    createdAt: string;
}

export interface ConversationPage {
    items: ConversationSummary[];
    totalPages: number;
    hasNextPage: boolean;
}
```

### Discriminated unions for state machines

```typescript
type Phase = 'idle' | 'loading' | 'streaming';

// Prefer useReducer when multiple related states form a state machine
interface ChatState {
    phase: Phase;
    messages: ChatMessage[];
    conversationId: string | null;
    activeToolName: string | null;
}
```

---

## State Management Patterns

### `useState` — single independent UI state

```typescript
const [isOpen, setIsOpen] = useState(false);
const [hasContent, setHasContent] = useState(false);
```

### `useReducer` — multiple related states (state machine)

Use when 3+ states change together, or transitions must be explicit:

```typescript
type ChatAction =
    | { type: 'SEND'; text: string }
    | { type: 'STREAM_START' }
    | { type: 'APPEND_TEXT'; chunk: string }
    | { type: 'STREAM_DONE' }
    | { type: 'ERROR' };

function chatReducer(state: ChatState, action: ChatAction): ChatState {
    switch (action.type) {
        case 'SEND':
            return { ...state, phase: 'loading', messages: [...state.messages, { role: 'user', content: action.text }] };
        case 'STREAM_START':
            return { ...state, phase: 'streaming', messages: [...state.messages, { role: 'assistant', content: '' }] };
        case 'APPEND_TEXT': {
            const msgs = [...state.messages];
            const last = msgs[msgs.length - 1];
            msgs[msgs.length - 1] = { ...last, content: last.content + action.chunk };
            return { ...state, messages: msgs };
        }
        case 'STREAM_DONE':
            return { ...state, phase: 'idle' };
        case 'ERROR':
            return { ...state, phase: 'idle' };
        default:
            return state;
    }
}

const [state, dispatch] = useReducer(chatReducer, initialState);
```

### React Context — global auth/i18n state

```typescript
// shared/contexts/AuthContext.ts
export const AuthContext = createContext<AuthContextValue | null>(null);

// shared/hooks/useAuth.ts
export function useAuth() {
    const ctx = useContext(AuthContext);
    if (!ctx) throw new Error('useAuth must be used within AuthProvider');
    return ctx;
}
```

---

## Data Fetching Patterns

### Axios service — one class per feature

```typescript
// features/conversation/services/conversationService.ts
class ConversationService {
    private static instance: ConversationService;
    static getInstance() { ... }

    async getConversations(pageNumber: number): Promise<ConversationPage> {
        const res = await aiAssistantApi.get(API_ENDPOINTS.CONVERSATION.LIST, { params: { pageNumber } });
        return res.data.value;
    }
}

export const conversationService = ConversationService.getInstance();
```

### SSE Streaming — fetch + ReadableStream

```typescript
async streamMessage(conversationId: string, message: string, callbacks: {
    onText: (text: string) => void;
    onThinking?: (thinking: string) => void;
    onToolUse?: (toolName: string) => void;
    onDone?: () => void;
}): Promise<void> {
    const response = await fetch(url, { method: 'POST', ... });
    const reader = response.body!.getReader();
    const decoder = new TextDecoder();
    let buffer = '';

    while (true) {
        const { done, value } = await reader.read();
        buffer += decoder.decode(value ?? new Uint8Array(), { stream: !done });
        const lines = buffer.split('\n');
        buffer = lines.pop() ?? '';

        for (const line of lines) {
            if (!line.startsWith('data: ')) continue;
            const raw = line.slice(6).trim();
            if (raw === '[DONE]') return;
            try {
                const evt = JSON.parse(raw);
                if (evt.type === 'text')     callbacks.onText(evt.text);
                if (evt.type === 'thinking') callbacks.onThinking?.(evt.thinking);
                if (evt.type === 'tool_use') callbacks.onToolUse?.(evt.block.name);
                if (evt.type === 'done')     callbacks.onDone?.();
            } catch { /* skip malformed */ }
        }

        if (done) break;
    }
}
```

---

## Hook Patterns

### `useCallback` — memoize handlers with deps

```typescript
const handleSend = useCallback(async () => {
    if (phase !== 'idle') return;
    dispatch({ type: 'SEND', text });
    // ...
}, [phase, conversationId]);  // recreate only when these change

const handleScroll = useCallback(() => {
    // refs only — no deps needed
}, []);
```

### `useRef` — mutable values that don't trigger re-render

```typescript
const userScrolledUp = useRef(false);   // mutable flag
const textareaRef = useRef<HTMLTextAreaElement>(null);  // DOM ref
```

### `useEffect` — side effects, specify deps precisely

```typescript
// Runs when urlConversationId changes (like URL navigation)
useEffect(() => {
    if (!urlConversationId) { dispatch({ type: 'RESET' }); return; }
    dispatch({ type: 'LOAD_START', conversationId: urlConversationId });
    conversationService.getConversationDetail(urlConversationId)
        .then(detail => dispatch({ type: 'LOAD_SUCCESS', messages: detail.messages }))
        .finally(() => dispatch({ type: 'LOAD_DONE' }));
}, [urlConversationId]);
```

---

## Component Patterns

### Early return for conditional renders

```typescript
export default function ChatPage() {
    // ...

    if (!chatStarted) return <WelcomeScreen />;   // early return

    return <ChatView />;                           // main render
}
```

### Immutability — never mutate state directly

```typescript
// ❌ Wrong
state.messages.push(newMsg);

// ✅ Correct — create new array
messages: [...state.messages, newMsg]

// ✅ Correct — create new object
{ ...state, phase: 'idle' }
```

### Feature index.ts — explicit public API

```typescript
// features/conversation/index.ts
export { ChatPage } from './pages/ChatPage';
export { conversationService } from './services/conversationService';
export type { ChatMessage, ConversationSummary } from './types';
// Do NOT export internal components used only within the feature
```

---

## Tailwind Patterns

```typescript
// Conditional classes — use template literal or object
<div className={`flex ${isUser ? 'justify-end' : 'justify-start'}`}>

// Multiple conditions — cn() helper (clsx + twMerge) if added
import { cn } from '@/shared/utils/cn';
<button className={cn('px-4 py-2 rounded', { 'opacity-50 cursor-not-allowed': disabled })}>
```

---

## Axios Setup (shared)

```typescript
// shared/api/aiAssistantApi.ts
const aiAssistantApi = axios.create({
    baseURL: import.meta.env.VITE_AI_ASSISTANT_API_URL,
    timeout: 120_000,
    headers: { 'Content-Type': 'application/json' },
});
```

---

## Code Review Checklist

- [ ] No `any` — use `unknown` and narrow, or proper interfaces
- [ ] No direct state mutation — use spread or create new arrays/objects
- [ ] `useEffect` deps array is complete and correct
- [ ] `useCallback` used for handlers passed as props or with non-trivial deps
- [ ] `useReducer` used when 3+ related states form a state machine
- [ ] Cross-feature imports do not exist — features only import from `shared/`
- [ ] Each feature has an `index.ts` that exports only its public API
- [ ] SSE streaming: `TextDecoder` flushed at stream end (`{ stream: !done }`)
- [ ] Streaming state updated via functional updater or `dispatch` (never stale closure)
- [ ] `key` props are stable IDs, not array indexes for dynamic lists
- [ ] Context used only for truly global state (auth, i18n) — not per-feature data

---

## Quick Reference

| Need | Solution |
|---|---|
| Simple UI state | `useState` |
| Related multi-state / state machine | `useReducer` |
| Global auth / i18n | React Context |
| HTTP requests | Axios service class (singleton) |
| SSE / streaming | `fetch` + `ReadableStream` + `TextDecoder` |
| Memoize handler | `useCallback([deps])` |
| DOM ref / mutable flag | `useRef` |
| Side effect on dep change | `useEffect([deps])` |
| Conditional classes | Template literal or `cn()` |
| Toast notification | `sonner` (`toast.success`, `toast.error`) |
| Markdown render | `react-markdown` + `remark-gfm` |
