// Mirrors the DTOs in EmployeeManagement.Application. Enums cross the wire as strings because
// the API registers JsonStringEnumConverter.

export type UserRole = 'Admin' | 'Manager' | 'Viewer'
export type EmployeeStatus = 'Active' | 'OnLeave' | 'Terminated'

export interface AuthResponse {
  accessToken: string
  expiresAtUtc: string
  email: string
  displayName: string
  role: UserRole
}

export interface RegisterRequest {
  email: string
  password: string
  displayName: string
  role: UserRole
}

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
  hasNextPage: boolean
  hasPreviousPage: boolean
}

export interface EmployeeResponse {
  id: number
  firstName: string
  lastName: string
  fullName: string
  email: string
  phoneNumber: string | null
  jobTitle: string
  salary: number
  hireDate: string
  status: EmployeeStatus
  departmentId: number
  departmentName: string
}

export interface CreateEmployeeRequest {
  firstName: string
  lastName: string
  email: string
  phoneNumber?: string | null
  jobTitle: string
  salary: number
  hireDate: string
  departmentId: number
}

export interface UpdateEmployeeRequest {
  firstName: string
  lastName: string
  phoneNumber?: string | null
  jobTitle: string
  salary: number
  status: EmployeeStatus
  departmentId: number
}

export interface DepartmentResponse {
  id: number
  name: string
  code: string
  description: string | null
  employeeCount: number
}

export interface CreateDepartmentRequest {
  name: string
  code: string
  description?: string | null
}

export interface UpdateDepartmentRequest {
  name: string
  description?: string | null
}

/** Sort keys the employees endpoint accepts. */
export type EmployeeSortBy = 'name' | 'hireDate' | 'salary' | 'email'

export interface EmployeeQuery {
  search?: string
  departmentId?: number | null
  status?: EmployeeStatus | null
  sortBy?: EmployeeSortBy
  sortDescending?: boolean
  page?: number
  pageSize?: number
}

/** RFC 7807, as the API's exception middleware writes it. */
export interface ProblemDetails {
  title?: string
  status?: number
  detail?: string
  instance?: string
  traceId?: string
  /** Present on a 400 from model validation, keyed by field name. */
  errors?: Record<string, string[]>
}
