import { useEffect, useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { departments as departmentsApi, employees as employeesApi } from '../api/endpoints'
import type { EmployeeResponse, EmployeeSortBy, EmployeeStatus } from '../api/types'
import { useAuth } from '../auth/useAuth'
import { PageHeader } from '../components/Layout'
import { Card, Dialog, Empty, ErrorBox, Loading, StatusBadge, formatDate, today } from '../components/ui'

const STATUSES: EmployeeStatus[] = ['Active', 'OnLeave', 'Terminated']
const PAGE_SIZE = 10

const SORTS: { value: EmployeeSortBy; label: string }[] = [
  { value: 'name', label: 'Name' },
  { value: 'hireDate', label: 'Hire date' },
  { value: 'salary', label: 'Salary' },
  { value: 'email', label: 'Email' },
]

const money = new Intl.NumberFormat(undefined, { maximumFractionDigits: 0 })

export function Employees() {
  const { canEdit, isAdmin } = useAuth()
  const queryClient = useQueryClient()

  const [searchInput, setSearchInput] = useState('')
  const [search, setSearch] = useState('')
  const [departmentId, setDepartmentId] = useState<number | null>(null)
  const [status, setStatus] = useState<EmployeeStatus | null>(null)
  const [sortBy, setSortBy] = useState<EmployeeSortBy>('name')
  const [sortDescending, setSortDescending] = useState(false)
  const [page, setPage] = useState(1)
  const [editing, setEditing] = useState<EmployeeResponse | 'new' | null>(null)

  // Debounced so typing a name does not fire a request per keystroke.
  useEffect(() => {
    const timer = setTimeout(() => {
      setSearch(searchInput)
      setPage(1)
    }, 300)
    return () => clearTimeout(timer)
  }, [searchInput])

  const departments = useQuery({ queryKey: ['departments'], queryFn: departmentsApi.list })

  const list = useQuery({
    queryKey: ['employees', { search, departmentId, status, sortBy, sortDescending, page }],
    queryFn: () =>
      employeesApi.search({
        search,
        departmentId,
        status,
        sortBy,
        sortDescending,
        page,
        pageSize: PAGE_SIZE,
      }),
    // Keeps the previous page on screen while the next one loads, instead of flashing a skeleton.
    placeholderData: (previous) => previous,
  })

  const remove = useMutation({
    mutationFn: (id: number) => employeesApi.remove(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['employees'] })
      queryClient.invalidateQueries({ queryKey: ['departments'] })
    },
  })

  return (
    <>
      <PageHeader title="Employees" description="Search, filter, sort and manage staff records." />

      <div className="content stack">
        {remove.isError && <ErrorBox error={remove.error} />}

        <Card
          title={list.data ? `${list.data.totalCount} employee${list.data.totalCount === 1 ? '' : 's'}` : 'Employees'}
          actions={
            canEdit && (
              <button type="button" className="btn btn-primary btn-sm" onClick={() => setEditing('new')}>
                Add employee
              </button>
            )
          }
        >
          <div className="card-body row">
            <div className="field field-inline">
              <label htmlFor="search">Search</label>
              <input
                id="search"
                placeholder="Name, email or job title"
                value={searchInput}
                onChange={(e) => setSearchInput(e.target.value)}
              />
            </div>

            <div className="field field-inline">
              <label htmlFor="department">Department</label>
              <select
                id="department"
                value={departmentId ?? ''}
                onChange={(e) => {
                  setDepartmentId(e.target.value ? Number(e.target.value) : null)
                  setPage(1)
                }}
              >
                <option value="">All</option>
                {departments.data?.map((d) => (
                  <option key={d.id} value={d.id}>
                    {d.name}
                  </option>
                ))}
              </select>
            </div>

            <div className="field field-inline">
              <label htmlFor="status">Status</label>
              <select
                id="status"
                value={status ?? ''}
                onChange={(e) => {
                  setStatus((e.target.value || null) as EmployeeStatus | null)
                  setPage(1)
                }}
              >
                <option value="">All</option>
                {STATUSES.map((s) => (
                  <option key={s} value={s}>
                    {s === 'OnLeave' ? 'On leave' : s}
                  </option>
                ))}
              </select>
            </div>

            <div className="field field-inline">
              <label htmlFor="sortBy">Sort by</label>
              <select
                id="sortBy"
                value={sortBy}
                onChange={(e) => {
                  setSortBy(e.target.value as EmployeeSortBy)
                  setPage(1)
                }}
              >
                {SORTS.map((s) => (
                  <option key={s.value} value={s.value}>
                    {s.label}
                  </option>
                ))}
              </select>
            </div>

            <button
              type="button"
              className="btn btn-sm"
              style={{ alignSelf: 'flex-end' }}
              onClick={() => {
                setSortDescending((d) => !d)
                setPage(1)
              }}
            >
              {sortDescending ? 'Descending' : 'Ascending'}
            </button>
          </div>

          {list.isPending ? (
            <Loading rows={5} />
          ) : list.isError ? (
            <div className="card-body">
              <ErrorBox error={list.error} />
            </div>
          ) : list.data.items.length === 0 ? (
            <Empty
              title="No employees match"
              hint={search || departmentId || status ? 'Try clearing the filters.' : 'Add one to get started.'}
            />
          ) : (
            <>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Name</th>
                      <th>Job title</th>
                      <th>Department</th>
                      <th className="num">Salary</th>
                      <th>Hired</th>
                      <th>Status</th>
                      {canEdit && <th />}
                    </tr>
                  </thead>
                  <tbody>
                    {list.data.items.map((e) => (
                      <tr key={e.id}>
                        <td>
                          <div>{e.fullName}</div>
                          <div className="faint">{e.email}</div>
                        </td>
                        <td>{e.jobTitle}</td>
                        <td className="muted">{e.departmentName}</td>
                        <td className="num">{money.format(e.salary)}</td>
                        <td className="nowrap muted">{formatDate(e.hireDate)}</td>
                        <td>
                          <StatusBadge status={e.status} />
                        </td>
                        {canEdit && (
                          <td className="nowrap">
                            <div className="row" style={{ gap: 6 }}>
                              <button type="button" className="btn btn-sm" onClick={() => setEditing(e)}>
                                Edit
                              </button>
                              {/* Deleting is Admin-only; the API returns 403 for a Manager. */}
                              {isAdmin && (
                                <button
                                  type="button"
                                  className="btn btn-sm btn-danger"
                                  disabled={remove.isPending}
                                  onClick={() => {
                                    if (confirm(`Delete ${e.fullName}? This cannot be undone.`)) {
                                      remove.mutate(e.id)
                                    }
                                  }}
                                >
                                  Delete
                                </button>
                              )}
                            </div>
                          </td>
                        )}
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              <div className="pager">
                <button
                  type="button"
                  className="btn btn-sm"
                  disabled={!list.data.hasPreviousPage}
                  onClick={() => setPage((p) => p - 1)}
                >
                  Previous
                </button>
                <span>
                  Page {list.data.page} of {Math.max(1, list.data.totalPages)}
                </span>
                <button
                  type="button"
                  className="btn btn-sm"
                  disabled={!list.data.hasNextPage}
                  onClick={() => setPage((p) => p + 1)}
                >
                  Next
                </button>
                {list.isFetching && <span className="faint row-end">Updating…</span>}
              </div>
            </>
          )}
        </Card>
      </div>

      {editing && (
        <EmployeeDialog
          employee={editing === 'new' ? null : editing}
          departments={departments.data ?? []}
          onClose={() => setEditing(null)}
        />
      )}
    </>
  )
}

function EmployeeDialog({
  employee,
  departments,
  onClose,
}: {
  employee: EmployeeResponse | null
  departments: { id: number; name: string }[]
  onClose: () => void
}) {
  const queryClient = useQueryClient()
  const isNew = employee === null

  const [firstName, setFirstName] = useState(employee?.firstName ?? '')
  const [lastName, setLastName] = useState(employee?.lastName ?? '')
  const [email, setEmail] = useState(employee?.email ?? '')
  const [phoneNumber, setPhoneNumber] = useState(employee?.phoneNumber ?? '')
  const [jobTitle, setJobTitle] = useState(employee?.jobTitle ?? '')
  const [salary, setSalary] = useState(String(employee?.salary ?? ''))
  const [hireDate, setHireDate] = useState(employee?.hireDate?.slice(0, 10) ?? today())
  const [departmentId, setDepartmentId] = useState(employee?.departmentId ?? departments[0]?.id ?? 0)
  const [status, setStatus] = useState<EmployeeStatus>(employee?.status ?? 'Active')

  const save = useMutation({
    mutationFn: () =>
      isNew
        ? employeesApi.create({
            firstName,
            lastName,
            email,
            phoneNumber: phoneNumber || null,
            jobTitle,
            salary: Number(salary || 0),
            hireDate,
            departmentId,
          })
        : employeesApi.update(employee.id, {
            firstName,
            lastName,
            phoneNumber: phoneNumber || null,
            jobTitle,
            salary: Number(salary || 0),
            status,
            departmentId,
          }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['employees'] })
      queryClient.invalidateQueries({ queryKey: ['departments'] })
      onClose()
    },
  })

  function onSubmit(event: FormEvent) {
    event.preventDefault()
    save.mutate()
  }

  return (
    <Dialog title={isNew ? 'Add employee' : `Edit ${employee.fullName}`} onClose={onClose}>
      <form className="stack" onSubmit={onSubmit}>
        <ErrorBox error={save.error} />

        <div className="row" style={{ alignItems: 'flex-start' }}>
          <div className="field" style={{ flex: 1 }}>
            <label htmlFor="firstName">First name</label>
            <input id="firstName" required value={firstName} onChange={(e) => setFirstName(e.target.value)} />
          </div>
          <div className="field" style={{ flex: 1 }}>
            <label htmlFor="lastName">Last name</label>
            <input id="lastName" required value={lastName} onChange={(e) => setLastName(e.target.value)} />
          </div>
        </div>

        {/* The update contract has no email field, so it is only editable on create. */}
        {isNew && (
          <div className="field">
            <label htmlFor="employeeEmail">Email</label>
            <input
              id="employeeEmail"
              type="email"
              required
              value={email}
              onChange={(e) => setEmail(e.target.value)}
            />
            <div className="hint">Must be unique, and cannot be changed afterwards.</div>
          </div>
        )}

        <div className="field">
          <label htmlFor="phoneNumber">Phone</label>
          <input id="phoneNumber" value={phoneNumber} onChange={(e) => setPhoneNumber(e.target.value)} />
        </div>

        <div className="row" style={{ alignItems: 'flex-start' }}>
          <div className="field" style={{ flex: 1 }}>
            <label htmlFor="jobTitle">Job title</label>
            <input id="jobTitle" required value={jobTitle} onChange={(e) => setJobTitle(e.target.value)} />
          </div>

          <div className="field" style={{ flex: 1 }}>
            <label htmlFor="salary">Salary</label>
            <input
              id="salary"
              type="number"
              min={0}
              step={1000}
              required
              value={salary}
              onChange={(e) => setSalary(e.target.value)}
            />
          </div>
        </div>

        {isNew && (
          <div className="field">
            <label htmlFor="hireDate">Hire date</label>
            <input
              id="hireDate"
              type="date"
              required
              value={hireDate}
              onChange={(e) => setHireDate(e.target.value)}
            />
          </div>
        )}

        <div className="row" style={{ alignItems: 'flex-start' }}>
          <div className="field" style={{ flex: 1 }}>
            <label htmlFor="employeeDepartment">Department</label>
            <select
              id="employeeDepartment"
              required
              value={departmentId}
              onChange={(e) => setDepartmentId(Number(e.target.value))}
            >
              {departments.map((d) => (
                <option key={d.id} value={d.id}>
                  {d.name}
                </option>
              ))}
            </select>
          </div>

          {!isNew && (
            <div className="field" style={{ flex: 1 }}>
              <label htmlFor="employeeStatus">Status</label>
              <select
                id="employeeStatus"
                value={status}
                onChange={(e) => setStatus(e.target.value as EmployeeStatus)}
              >
                {STATUSES.map((s) => (
                  <option key={s} value={s}>
                    {s === 'OnLeave' ? 'On leave' : s}
                  </option>
                ))}
              </select>
            </div>
          )}
        </div>

        <div className="row">
          <button type="submit" className="btn btn-primary" disabled={save.isPending || departments.length === 0}>
            {save.isPending ? 'Saving…' : isNew ? 'Create' : 'Save changes'}
          </button>
          <button type="button" className="btn" onClick={onClose}>
            Cancel
          </button>
          {departments.length === 0 && <span className="hint">Create a department first.</span>}
        </div>
      </form>
    </Dialog>
  )
}
