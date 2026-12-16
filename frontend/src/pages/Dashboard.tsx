import { useQuery } from '@tanstack/react-query'
import { departments as departmentsApi, employees as employeesApi } from '../api/endpoints'
import { useAuth } from '../auth/useAuth'
import { PageHeader } from '../components/Layout'
import { Card, Empty, ErrorBox, Loading, Stat, StatusBadge, formatDate } from '../components/ui'

const money = new Intl.NumberFormat(undefined, { maximumFractionDigits: 0 })

export function Dashboard() {
  const { session } = useAuth()

  const departments = useQuery({ queryKey: ['departments'], queryFn: departmentsApi.list })

  // There is no statistics endpoint on this API, so the headline figures come from the list
  // endpoints: a one-row page is the cheapest way to read a filtered total count.
  const total = useQuery({
    queryKey: ['employees', 'count', 'all'],
    queryFn: () => employeesApi.search({ pageSize: 1 }),
  })

  const active = useQuery({
    queryKey: ['employees', 'count', 'Active'],
    queryFn: () => employeesApi.search({ status: 'Active', pageSize: 1 }),
  })

  const onLeave = useQuery({
    queryKey: ['employees', 'count', 'OnLeave'],
    queryFn: () => employeesApi.search({ status: 'OnLeave', pageSize: 1 }),
  })

  const recent = useQuery({
    queryKey: ['employees', 'recent'],
    queryFn: () => employeesApi.search({ sortBy: 'hireDate', sortDescending: true, pageSize: 5 }),
  })

  const loading = total.isPending || departments.isPending
  const error = total.error ?? departments.error

  return (
    <>
      <PageHeader title="Dashboard" description={`Signed in as ${session?.displayName ?? ''}.`} />

      <div className="content stack">
        {error && <ErrorBox error={error} />}

        <div className="grid grid-stats">
          {loading ? (
            <Card>
              <Loading rows={2} />
            </Card>
          ) : (
            <>
              <Stat
                label="Employees"
                value={total.data?.totalCount ?? '—'}
                note={`${departments.data?.length ?? 0} departments`}
              />
              <Stat label="Active" value={active.data?.totalCount ?? '—'} />
              <Stat label="On leave" value={onLeave.data?.totalCount ?? '—'} />
              <Stat
                label="Largest department"
                value={largestName(departments.data) ?? '—'}
                note={largestNote(departments.data)}
              />
            </>
          )}
        </div>

        <div className="grid grid-2">
          <Card title="Headcount by department">
            {departments.isPending ? (
              <Loading rows={3} />
            ) : departments.data!.length === 0 ? (
              <Empty title="No departments yet" hint="Every employee belongs to one, so start there." />
            ) : (
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Code</th>
                      <th>Department</th>
                      <th className="num">Employees</th>
                    </tr>
                  </thead>
                  <tbody>
                    {[...departments.data!]
                      .sort((a, b) => b.employeeCount - a.employeeCount)
                      .map((d) => (
                        <tr key={d.id}>
                          <td className="faint nowrap">{d.code}</td>
                          <td>{d.name}</td>
                          <td className="num">{d.employeeCount}</td>
                        </tr>
                      ))}
                  </tbody>
                </table>
              </div>
            )}
          </Card>

          <Card title="Recent hires">
            {recent.isPending ? (
              <Loading rows={3} />
            ) : recent.isError ? (
              <div className="card-body">
                <ErrorBox error={recent.error} />
              </div>
            ) : recent.data.items.length === 0 ? (
              <Empty title="No employees yet" />
            ) : (
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Name</th>
                      <th>Job title</th>
                      <th>Hired</th>
                      <th>Status</th>
                    </tr>
                  </thead>
                  <tbody>
                    {recent.data.items.map((e) => (
                      <tr key={e.id}>
                        <td>
                          <div>{e.fullName}</div>
                          <div className="faint">{e.departmentName}</div>
                        </td>
                        <td>{e.jobTitle}</td>
                        <td className="nowrap muted">{formatDate(e.hireDate)}</td>
                        <td>
                          <StatusBadge status={e.status} />
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </Card>
        </div>
      </div>
    </>
  )
}

function largest(departments?: { name: string; employeeCount: number }[]) {
  if (!departments?.length) return null
  return departments.reduce((a, b) => (b.employeeCount > a.employeeCount ? b : a))
}

function largestName(departments?: { name: string; employeeCount: number }[]) {
  return largest(departments)?.name
}

function largestNote(departments?: { name: string; employeeCount: number }[]) {
  const top = largest(departments)
  return top ? `${money.format(top.employeeCount)} employees` : undefined
}
