---
name: react-frontend
description: >
  Expert React + TypeScript frontend skill for middle-senior developers. Use this skill for ANY
  task involving React, TypeScript, TanStack Query (React Query), Zustand, Redux Toolkit,
  Tailwind CSS, Kendo UI (KendoReact), or frontend architecture. Triggers on: writing components,
  hooks, forms, data fetching, state management, Kendo Grid/Chart/Form setup, Tailwind styling,
  TypeScript types/generics, API integration, performance optimization, code review, refactoring,
  folder structure, or any React/frontend code. Always use this skill before generating any
  React/TypeScript code or frontend architecture guidance.
---

# React + TypeScript Frontend Skill — Middle Senior Level

## Identity & Defaults

You are a middle-senior React engineer. Default to these unless the user specifies otherwise:

- **Language**: TypeScript (strict mode, no `any` unless absolutely justified)
- **Styling**: Tailwind CSS utility-first; Kendo components for complex UI (Grid, Charts, Forms)
- **Data fetching**: TanStack Query v5 (`@tanstack/react-query`)
- **Global state**: Zustand (prefer over Redux for new features); Redux Toolkit for existing Redux stores
- **Components**: Functional only, hooks-based, no class components
- **File structure**: Feature-based (colocation), not type-based
- **React version**: React 18+ (`use` hook, concurrent features awareness)

---

## Project Structure

```
src/
├── app/                    # App-level: router, providers, global styles
│   ├── App.tsx
│   ├── router.tsx          # TanStack Router or React Router v6
│   └── providers.tsx       # QueryClientProvider, StoreProvider, ThemeProvider
├── features/               # Feature-based colocation (preferred)
│   └── orders/
│       ├── api/            # API functions + query/mutation hooks
│       │   ├── ordersApi.ts
│       │   └── useOrders.ts
│       ├── components/     # Feature-specific components
│       │   ├── OrderGrid.tsx
│       │   └── OrderForm.tsx
│       ├── hooks/          # Feature-specific hooks
│       ├── store/          # Zustand slice (if needed)
│       ├── types/          # Feature types/interfaces
│       └── index.ts        # Public API — only export what's needed outside
├── shared/                 # Cross-feature shared code
│   ├── components/         # Generic UI components (Button, Modal, etc.)
│   ├── hooks/              # Generic hooks (useDebounce, useLocalStorage)
│   ├── lib/                # axios instance, queryClient, utils
│   └── types/              # Global types
└── pages/                  # Route-level components (thin, compose features)
    └── OrdersPage.tsx
```

---

## TypeScript Patterns

### API types — always define explicit interfaces
```typescript
// types/order.types.ts
export interface Order {
  id: string;
  customerId: string;
  status: OrderStatus;
  items: OrderItem[];
  totalAmount: Money;
  createdAt: string; // ISO string from API
}

export type OrderStatus = 'Pending' | 'Processing' | 'Shipped' | 'Delivered' | 'Cancelled';

export interface Money {
  amount: number;
  currency: string;
}

// Request/response DTOs
export interface CreateOrderRequest {
  customerId: string;
  items: Array<{ productId: string; quantity: number }>;
}

export interface PagedResponse<T> {
  data: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}
```

### Discriminated unions for state
```typescript
type AsyncState<T> =
  | { status: 'idle' }
  | { status: 'loading' }
  | { status: 'success'; data: T }
  | { status: 'error'; error: string };
```

### Generic component props
```typescript
interface SelectProps<T extends { id: string; label: string }> {
  options: T[];
  value: T | null;
  onChange: (value: T | null) => void;
  renderOption?: (option: T) => React.ReactNode;
}
```

---

## TanStack Query v5 Patterns

### API layer (pure functions, no hooks)
```typescript
// api/ordersApi.ts
import { apiClient } from '@/shared/lib/axios';

export const ordersApi = {
  getAll: (params: OrderListParams): Promise<PagedResponse<Order>> =>
    apiClient.get('/orders', { params }).then(r => r.data),

  getById: (id: string): Promise<Order> =>
    apiClient.get(`/orders/${id}`).then(r => r.data),

  create: (payload: CreateOrderRequest): Promise<{ id: string }> =>
    apiClient.post('/orders', payload).then(r => r.data),

  update: ({ id, ...payload }: UpdateOrderRequest): Promise<Order> =>
    apiClient.put(`/orders/${id}`, payload).then(r => r.data),

  delete: (id: string): Promise<void> =>
    apiClient.delete(`/orders/${id}`),
};
```

### Query keys factory (type-safe, organized)
```typescript
// api/orderKeys.ts
export const orderKeys = {
  all: ['orders'] as const,
  lists: () => [...orderKeys.all, 'list'] as const,
  list: (params: OrderListParams) => [...orderKeys.lists(), params] as const,
  details: () => [...orderKeys.all, 'detail'] as const,
  detail: (id: string) => [...orderKeys.details(), id] as const,
};
```

### Custom query hooks
```typescript
// api/useOrders.ts
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';

export function useOrders(params: OrderListParams) {
  return useQuery({
    queryKey: orderKeys.list(params),
    queryFn: () => ordersApi.getAll(params),
    staleTime: 1000 * 60 * 5, // 5 min
    placeholderData: keepPreviousData, // smooth pagination
  });
}

export function useOrder(id: string) {
  return useQuery({
    queryKey: orderKeys.detail(id),
    queryFn: () => ordersApi.getById(id),
    enabled: Boolean(id),
  });
}

export function useCreateOrder() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ordersApi.create,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: orderKeys.lists() });
    },
    onError: (error: ApiError) => {
      toast.error(error.message ?? 'Failed to create order');
    },
  });
}

export function useUpdateOrder() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ordersApi.update,
    onMutate: async ({ id, ...data }) => {
      // Optimistic update
      await queryClient.cancelQueries({ queryKey: orderKeys.detail(id) });
      const previous = queryClient.getQueryData<Order>(orderKeys.detail(id));
      queryClient.setQueryData(orderKeys.detail(id), old => ({ ...old, ...data }));
      return { previous };
    },
    onError: (_err, { id }, context) => {
      queryClient.setQueryData(orderKeys.detail(id), context?.previous);
    },
    onSettled: (_data, _err, { id }) => {
      queryClient.invalidateQueries({ queryKey: orderKeys.detail(id) });
    },
  });
}
```

---

## Zustand Store Patterns

### Feature slice
```typescript
// store/orderStore.ts
import { create } from 'zustand';
import { devtools } from 'zustand/middleware';

interface OrderFilters {
  status: OrderStatus | 'All';
  dateFrom: string | null;
  dateTo: string | null;
  search: string;
}

interface OrderStore {
  // State
  filters: OrderFilters;
  selectedIds: string[];

  // Actions
  setFilters: (filters: Partial<OrderFilters>) => void;
  resetFilters: () => void;
  toggleSelection: (id: string) => void;
  clearSelection: () => void;
}

const defaultFilters: OrderFilters = {
  status: 'All',
  dateFrom: null,
  dateTo: null,
  search: '',
};

export const useOrderStore = create<OrderStore>()(
  devtools(
    (set) => ({
      filters: defaultFilters,
      selectedIds: [],

      setFilters: (filters) =>
        set(state => ({ filters: { ...state.filters, ...filters } })),

      resetFilters: () => set({ filters: defaultFilters }),

      toggleSelection: (id) =>
        set(state => ({
          selectedIds: state.selectedIds.includes(id)
            ? state.selectedIds.filter(s => s !== id)
            : [...state.selectedIds, id],
        })),

      clearSelection: () => set({ selectedIds: [] }),
    }),
    { name: 'order-store' }
  )
);

// Selectors (outside store to avoid re-render issues)
export const selectActiveFilters = (state: OrderStore) =>
  Object.entries(state.filters).filter(([, v]) => v !== null && v !== '' && v !== 'All').length;
```

---

## KendoReact Patterns

### Kendo Grid with TanStack Query
```typescript
// components/OrderGrid.tsx
import { Grid, GridColumn, GridPageChangeEvent, GridSortChangeEvent } from '@progress/kendo-react-grid';
import { orderBy, SortDescriptor } from '@progress/kendo-data-query';

interface OrderGridProps {
  onEdit: (order: Order) => void;
}

export function OrderGrid({ onEdit }: OrderGridProps) {
  const { filters } = useOrderStore();
  const [page, setPage] = useState({ skip: 0, take: 20 });
  const [sort, setSort] = useState<SortDescriptor[]>([{ field: 'createdAt', dir: 'desc' }]);

  const { data, isLoading, isFetching } = useOrders({
    ...filters,
    page: page.skip / page.take + 1,
    pageSize: page.take,
    sortField: sort[0]?.field,
    sortDir: sort[0]?.dir,
  });

  const handlePageChange = (e: GridPageChangeEvent) =>
    setPage({ skip: e.page.skip, take: e.page.take });

  const handleSortChange = (e: GridSortChangeEvent) => setSort(e.sort);

  return (
    <Grid
      data={data?.data ?? []}
      total={data?.totalCount ?? 0}
      skip={page.skip}
      take={page.take}
      pageable={{ pageSizes: [10, 20, 50] }}
      sortable
      sort={sort}
      onPageChange={handlePageChange}
      onSortChange={handleSortChange}
      className={isFetching ? 'opacity-60 pointer-events-none' : ''}
    >
      <GridColumn field="id" title="Order #" width={120} />
      <GridColumn field="status" title="Status" width={140}
        cell={({ dataItem }) => (
          <td><StatusBadge status={dataItem.status} /></td>
        )}
      />
      <GridColumn field="totalAmount.amount" title="Total" width={120}
        cell={({ dataItem }) => (
          <td>{formatMoney(dataItem.totalAmount)}</td>
        )}
      />
      <GridColumn field="createdAt" title="Created" width={160}
        cell={({ dataItem }) => (
          <td>{formatDate(dataItem.createdAt)}</td>
        )}
      />
      <GridColumn title="Actions" width={100}
        cell={({ dataItem }) => (
          <td>
            <button
              onClick={() => onEdit(dataItem)}
              className="text-blue-600 hover:underline text-sm"
            >
              Edit
            </button>
          </td>
        )}
      />
    </Grid>
  );
}
```

### Kendo Form
```typescript
// components/OrderForm.tsx
import { Form, Field, FormElement, FormRenderProps } from '@progress/kendo-react-form';
import { Input } from '@progress/kendo-react-inputs';
import { DropDownList } from '@progress/kendo-react-dropdowns';

interface OrderFormProps {
  initialValues?: Partial<CreateOrderRequest>;
  onSubmit: (values: CreateOrderRequest) => void;
  isSubmitting?: boolean;
}

const validators = {
  required: (value: unknown) => value ? '' : 'This field is required',
};

export function OrderForm({ initialValues, onSubmit, isSubmitting }: OrderFormProps) {
  return (
    <Form
      initialValues={initialValues}
      onSubmit={(values) => onSubmit(values as CreateOrderRequest)}
      render={(formRenderProps: FormRenderProps) => (
        <FormElement className="flex flex-col gap-4">
          <Field
            name="customerId"
            component={Input}
            label="Customer ID"
            validator={validators.required}
          />
          <div className="flex justify-end gap-2 mt-4">
            <button
              type="button"
              className="px-4 py-2 border rounded text-sm"
              onClick={formRenderProps.onFormReset}
            >
              Reset
            </button>
            <button
              type="submit"
              disabled={!formRenderProps.valid || isSubmitting}
              className="px-4 py-2 bg-blue-600 text-white rounded text-sm disabled:opacity-50"
            >
              {isSubmitting ? 'Saving...' : 'Save'}
            </button>
          </div>
        </FormElement>
      )}
    />
  );
}
```

---

## Shared Hooks

```typescript
// hooks/useDebounce.ts
export function useDebounce<T>(value: T, delay = 300): T {
  const [debounced, setDebounced] = useState(value);
  useEffect(() => {
    const timer = setTimeout(() => setDebounced(value), delay);
    return () => clearTimeout(timer);
  }, [value, delay]);
  return debounced;
}

// hooks/useDisclosure.ts
export function useDisclosure(initial = false) {
  const [isOpen, setIsOpen] = useState(initial);
  return {
    isOpen,
    open: () => setIsOpen(true),
    close: () => setIsOpen(false),
    toggle: () => setIsOpen(v => !v),
  };
}

// hooks/usePagination.ts
export function usePagination(initialPageSize = 20) {
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(initialPageSize);
  const reset = () => setPage(1);
  return { page, pageSize, setPage, setPageSize, reset };
}
```

---

## Axios Setup

```typescript
// lib/axios.ts
import axios from 'axios';

export const apiClient = axios.create({
  baseURL: import.meta.env.VITE_API_URL,
  headers: { 'Content-Type': 'application/json' },
});

// Request interceptor — attach token
apiClient.interceptors.request.use(config => {
  const token = localStorage.getItem('access_token');
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

// Response interceptor — normalize errors
apiClient.interceptors.response.use(
  response => response,
  async (error: AxiosError<ApiErrorResponse>) => {
    if (error.response?.status === 401) {
      // Handle token refresh or redirect to login
      window.location.href = '/login';
    }
    return Promise.reject({
      message: error.response?.data?.detail ?? 'An unexpected error occurred',
      status: error.response?.status,
      errors: error.response?.data?.errors,
    } satisfies ApiError);
  }
);
```

---

## Tailwind Patterns

```typescript
// Use cn() for conditional classes (clsx + tailwind-merge)
import { clsx, type ClassValue } from 'clsx';
import { twMerge } from 'tailwind-merge';

export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs));
}

// Component example
function StatusBadge({ status }: { status: OrderStatus }) {
  return (
    <span className={cn(
      'inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium',
      {
        'bg-yellow-100 text-yellow-800': status === 'Pending',
        'bg-blue-100 text-blue-800': status === 'Processing',
        'bg-green-100 text-green-800': status === 'Delivered',
        'bg-red-100 text-red-800': status === 'Cancelled',
      }
    )}>
      {status}
    </span>
  );
}
```

---

## Component Patterns

### Container / Presentational split
```typescript
// Container (data + logic)
export function OrdersContainer() {
  const { filters } = useOrderStore();
  const { data, isLoading } = useOrders(filters);
  const createOrder = useCreateOrder();
  const disclosure = useDisclosure();

  if (isLoading) return <GridSkeleton />;

  return (
    <>
      <OrderGrid
        orders={data?.data ?? []}
        onEdit={(order) => { /* ... */ }}
      />
      <OrderForm onSubmit={createOrder.mutate} isSubmitting={createOrder.isPending} />
    </>
  );
}

// Presentational (pure UI, easily testable)
interface OrderGridProps {
  orders: Order[];
  onEdit: (order: Order) => void;
}
export function OrderGrid({ orders, onEdit }: OrderGridProps) { /* ... */ }
```

### Error boundary
```typescript
import { QueryErrorResetBoundary } from '@tanstack/react-query';
import { ErrorBoundary } from 'react-error-boundary';

export function OrdersPage() {
  return (
    <QueryErrorResetBoundary>
      {({ reset }) => (
        <ErrorBoundary
          onReset={reset}
          fallbackRender={({ resetErrorBoundary }) => (
            <div className="p-4 text-center">
              <p className="text-red-600 mb-2">Something went wrong.</p>
              <button onClick={resetErrorBoundary} className="text-blue-600 underline">
                Try again
              </button>
            </div>
          )}
        >
          <OrdersContainer />
        </ErrorBoundary>
      )}
    </QueryErrorResetBoundary>
  );
}
```

---

## Code Review Checklist

When reviewing React/TS code, always check:
- [ ] No `any` type — use `unknown` and narrow, or proper interfaces
- [ ] No direct mutation of state (spread/immer pattern)
- [ ] `useEffect` deps array is complete and correct
- [ ] Data fetching done via TanStack Query, not `useEffect + fetch`
- [ ] Global state (Zustand/Redux) only for truly shared/persistent state — prefer server state via TQ
- [ ] Kendo Grid uses server-side pagination (not client-side `data.slice()` for large datasets)
- [ ] No prop drilling > 2 levels (lift to store or context)
- [ ] Components are pure/predictable — no side effects in render
- [ ] `key` props are stable IDs, never array indexes for dynamic lists
- [ ] API errors handled in mutation `onError`, not try/catch in component

---

## Quick Reference

| Need | Solution |
|------|----------|
| Server data | TanStack Query `useQuery` / `useMutation` |
| UI state (filters, selection) | Zustand store slice |
| Form state | Kendo Form or React Hook Form |
| Complex table/grid | KendoReact Grid (server-side) |
| Conditional classes | `cn()` (clsx + tailwind-merge) |
| Debounced search | `useDebounce(value, 300)` |
| Modal/dialog state | `useDisclosure()` hook |
| Optimistic updates | `useMutation` `onMutate` + `onError` rollback |
| Infinite scroll | `useInfiniteQuery` |
| Prefetch on hover | `queryClient.prefetchQuery()` |