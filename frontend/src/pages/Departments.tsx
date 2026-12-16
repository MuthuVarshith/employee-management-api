import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { departments as departmentsApi } from '../api/endpoints'
import type { DepartmentResponse } from '../api/types'
import { useAuth } from '../auth/useAuth'
import { PageHeader } from '../components/Layout'
import { Card, Dialog, Empty, ErrorBox, Loading } from '../components/ui'

export function Departments() {
  const { isAdmin } = useAuth()
  const queryClient = useQueryClient()

  const [editing, setEditing] = useState<DepartmentResponse | 'new' | null>(null)

  const list = useQuery({ queryKey: ['departments'], queryFn: departmentsApi.list })

  const remove = useMutation({
    mutationFn: (id: number) => departmentsApi.remove(id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['departments'] }),
  })

  return (
    <>
      <PageHeader title="Departments" description="Structure and headcount." />

      <div className="content stack">
        {remove.isError && <ErrorBox error={remove.error} />}

        <Card
          title={list.data ? `${list.data.length} department${list.data.length === 1 ? '' : 's'}` : 'Departments'}
          actions={
            // Every write on this controller is Admin-only.
            isAdmin && (
              <button type="button" className="btn btn-primary btn-sm" onClick={() => setEditing('new')}>
                Add department
              </button>
            )
          }
        >
          {list.isPending ? (
            <Loading rows={4} />
          ) : list.isError ? (
            <div className="card-body">
              <ErrorBox error={list.error} />
            </div>
          ) : list.data.length === 0 ? (
            <Empty title="No departments yet" hint="Every employee belongs to one, so start here." />
          ) : (
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Code</th>
                    <th>Name</th>
                    <th>Description</th>
                    <th className="num">Employees</th>
                    {isAdmin && <th />}
                  </tr>
                </thead>
                <tbody>
                  {list.data.map((d) => (
                    <tr key={d.id}>
                      <td className="nowrap faint">{d.code}</td>
                      <td>{d.name}</td>
                      <td className="muted">{d.description ?? <span className="faint">—</span>}</td>
                      <td className="num">{d.employeeCount}</td>
                      {isAdmin && (
                        <td className="nowrap">
                          <div className="row" style={{ gap: 6 }}>
                            <button type="button" className="btn btn-sm" onClick={() => setEditing(d)}>
                              Edit
                            </button>
                            <button
                              type="button"
                              className="btn btn-sm btn-danger"
                              disabled={remove.isPending}
                              onClick={() => {
                                // The API returns 409 while the department still has staff.
                                if (confirm(`Delete ${d.name}?`)) remove.mutate(d.id)
                              }}
                            >
                              Delete
                            </button>
                          </div>
                        </td>
                      )}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </Card>
      </div>

      {editing && (
        <DepartmentDialog
          department={editing === 'new' ? null : editing}
          onClose={() => setEditing(null)}
        />
      )}
    </>
  )
}

function DepartmentDialog({
  department,
  onClose,
}: {
  department: DepartmentResponse | null
  onClose: () => void
}) {
  const queryClient = useQueryClient()
  const isNew = department === null

  const [name, setName] = useState(department?.name ?? '')
  const [code, setCode] = useState(department?.code ?? '')
  const [description, setDescription] = useState(department?.description ?? '')

  const save = useMutation({
    mutationFn: () =>
      isNew
        ? departmentsApi.create({ name, code, description: description || null })
        : departmentsApi.update(department.id, { name, description: description || null }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['departments'] })
      onClose()
    },
  })

  function onSubmit(event: FormEvent) {
    event.preventDefault()
    save.mutate()
  }

  return (
    <Dialog title={isNew ? 'Add department' : `Edit ${department.name}`} onClose={onClose}>
      <form className="stack" onSubmit={onSubmit}>
        <ErrorBox error={save.error} />

        <div className="field">
          <label htmlFor="departmentName">Name</label>
          <input
            id="departmentName"
            required
            maxLength={120}
            value={name}
            onChange={(e) => setName(e.target.value)}
          />
        </div>

        {/* The update contract has no code field, so it is fixed once created. */}
        {isNew && (
          <div className="field">
            <label htmlFor="departmentCode">Code</label>
            <input
              id="departmentCode"
              required
              maxLength={10}
              placeholder="ENG"
              pattern="[A-Z0-9\-]+"
              value={code}
              onChange={(e) => setCode(e.target.value.toUpperCase())}
            />
            <div className="hint">Upper-case letters, digits or hyphens. Unique, and fixed after creation.</div>
          </div>
        )}

        <div className="field">
          <label htmlFor="departmentDescription">Description</label>
          <textarea
            id="departmentDescription"
            maxLength={500}
            value={description}
            onChange={(e) => setDescription(e.target.value)}
          />
        </div>

        <div className="row">
          <button type="submit" className="btn btn-primary" disabled={save.isPending}>
            {save.isPending ? 'Saving…' : isNew ? 'Create' : 'Save changes'}
          </button>
          <button type="button" className="btn" onClick={onClose}>
            Cancel
          </button>
        </div>
      </form>
    </Dialog>
  )
}
