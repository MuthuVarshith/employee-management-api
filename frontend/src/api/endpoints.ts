import { api } from './client'
import type {
  AuthResponse,
  CreateDepartmentRequest,
  CreateEmployeeRequest,
  DepartmentResponse,
  EmployeeQuery,
  EmployeeResponse,
  PagedResult,
  RegisterRequest,
  UpdateDepartmentRequest,
  UpdateEmployeeRequest,
} from './types'

export const auth = {
  login: (email: string, password: string) =>
    api<AuthResponse>('/api/auth/login', { method: 'POST', body: { email, password } }),

  register: (body: RegisterRequest) =>
    api<AuthResponse>('/api/auth/register', { method: 'POST', body }),
}

export const employees = {
  // The query object maps straight onto EmployeeQuery's binding; empty values are dropped
  // by the client so the API sees its own defaults.
  search: (params: EmployeeQuery) =>
    api<PagedResult<EmployeeResponse>>('/api/employees', { query: { ...params } }),

  get: (id: number) => api<EmployeeResponse>(`/api/employees/${id}`),

  create: (body: CreateEmployeeRequest) =>
    api<EmployeeResponse>('/api/employees', { method: 'POST', body }),

  update: (id: number, body: UpdateEmployeeRequest) =>
    api<EmployeeResponse>(`/api/employees/${id}`, { method: 'PUT', body }),

  remove: (id: number) => api<void>(`/api/employees/${id}`, { method: 'DELETE' }),
}

export const departments = {
  list: () => api<DepartmentResponse[]>('/api/departments'),

  get: (id: number) => api<DepartmentResponse>(`/api/departments/${id}`),

  create: (body: CreateDepartmentRequest) =>
    api<DepartmentResponse>('/api/departments', { method: 'POST', body }),

  update: (id: number, body: UpdateDepartmentRequest) =>
    api<DepartmentResponse>(`/api/departments/${id}`, { method: 'PUT', body }),

  remove: (id: number) => api<void>(`/api/departments/${id}`, { method: 'DELETE' }),
}
