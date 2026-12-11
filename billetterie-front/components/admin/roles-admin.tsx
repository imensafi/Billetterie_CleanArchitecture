"use client"

import { useState } from "react"
import useSWR from "swr"
import { toast } from "sonner"
import { Lock, Pencil, Plus, Trash2 } from "lucide-react"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card"
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog"
import { Input } from "@/components/ui/input"
import { Skeleton } from "@/components/ui/skeleton"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { ConfirmDialog } from "@/components/confirm-dialog"
import { FormField, NativeSelect, useFormErrors } from "@/components/form-field"
import { Pagination } from "@/components/pagination"
import { EmptyState, ErrorState, PageHeader, TableSkeleton } from "@/components/states"
import { api, getErrorMessage } from "@/lib/api"
import { usePaged } from "@/lib/hooks"
import type { Role, RoleAssignment, Utilisateur } from "@/lib/types"

// Rôles du système : ils ne peuvent être ni renommés ni supprimés
const SYSTEM_ROLES = ["Admin", "Spectateur"]

export function RolesAdmin() {
  const roles = useSWR<Role[]>("/api/roles")
  const users = usePaged<Utilisateur>("/api/roles/users")

  async function refreshAll() {
    await Promise.all([roles.mutate(), users.mutate()])
  }

  return (
    <div>
      <PageHeader title="Rôles" description="Créez, modifiez et supprimez les rôles, puis attribuez-les aux utilisateurs." />
      <div className="grid gap-6 lg:grid-cols-[380px_1fr]">
        <RolesCard roles={roles.data} error={roles.error} onChanged={refreshAll} />
        <Card>
          <CardHeader>
            <CardTitle>Utilisateurs</CardTitle>
            <CardDescription>Attribuez ou retirez un rôle à chaque utilisateur.</CardDescription>
          </CardHeader>
          <CardContent>
            {users.error ? (
              <ErrorState message={getErrorMessage(users.error)} />
            ) : users.isLoading || !users.data ? (
              <TableSkeleton />
            ) : users.data.items.length === 0 ? (
              <EmptyState title="Aucun utilisateur" />
            ) : (
              <div className="grid gap-4">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>Utilisateur</TableHead>
                      <TableHead>Rôles</TableHead>
                      <TableHead className="text-right">Gestion</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {users.data.items.map((u) => (
                      <UserRow key={u.id} user={u} roles={roles.data ?? []} onChanged={() => users.mutate()} />
                    ))}
                  </TableBody>
                </Table>
                <Pagination
                  page={users.page}
                  totalPages={users.data.totalPages}
                  totalCount={users.data.totalCount}
                  onPageChange={users.setPage}
                  label="utilisateur(s)"
                />
              </div>
            )}
          </CardContent>
        </Card>
      </div>
    </div>
  )
}

function RolesCard({
  roles,
  error,
  onChanged,
}: {
  roles?: Role[]
  error?: unknown
  onChanged: () => Promise<unknown>
}) {
  const [name, setName] = useState("")
  const [loading, setLoading] = useState(false)
  const [editing, setEditing] = useState<Role | null>(null)
  const [toDelete, setToDelete] = useState<Role | null>(null)
  const { errors, handleError, reset } = useFormErrors()

  async function handleCreate(e: React.FormEvent) {
    e.preventDefault()
    reset()
    setLoading(true)
    try {
      await api("/api/roles", { method: "POST", body: { name: name.trim() } })
      toast.success(`Rôle « ${name.trim()} » créé.`)
      setName("")
      await onChanged()
    } catch (err) {
      handleError(err)
    } finally {
      setLoading(false)
    }
  }

  async function handleDelete() {
    if (!toDelete) return
    try {
      await api(`/api/roles/${encodeURIComponent(toDelete.name)}`, { method: "DELETE" })
      toast.success(`Rôle « ${toDelete.name} » supprimé.`)
      await onChanged()
    } catch (err) {
      toast.error(getErrorMessage(err))
      throw err
    }
  }

  return (
    <Card className="h-fit">
      <CardHeader>
        <CardTitle>Rôles existants</CardTitle>
        <CardDescription>Les rôles Admin et Spectateur sont protégés.</CardDescription>
      </CardHeader>
      <CardContent className="grid gap-4">
        {error ? (
          <ErrorState message={getErrorMessage(error)} />
        ) : !roles ? (
          <Skeleton className="h-24 w-full" />
        ) : roles.length === 0 ? (
          <EmptyState title="Aucun rôle" />
        ) : (
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Nom</TableHead>
                <TableHead className="text-right">Actions</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {roles.map((r) => {
                const isSystem = SYSTEM_ROLES.includes(r.name)
                return (
                  <TableRow key={r.name}>
                    <TableCell>
                      <span className="flex items-center gap-2 font-medium">
                        {r.name}
                        {isSystem && (
                          <Badge variant="secondary" className="gap-1">
                            <Lock aria-hidden="true" />
                            Système
                          </Badge>
                        )}
                      </span>
                    </TableCell>
                    <TableCell className="text-right">
                      {!isSystem && (
                        <div className="flex justify-end gap-1">
                          <Button
                            variant="ghost"
                            size="icon-sm"
                            onClick={() => setEditing(r)}
                            aria-label={`Renommer le rôle ${r.name}`}
                          >
                            <Pencil aria-hidden="true" />
                          </Button>
                          <Button
                            variant="ghost"
                            size="icon-sm"
                            onClick={() => setToDelete(r)}
                            aria-label={`Supprimer le rôle ${r.name}`}
                          >
                            <Trash2 className="text-destructive" aria-hidden="true" />
                          </Button>
                        </div>
                      )}
                    </TableCell>
                  </TableRow>
                )
              })}
            </TableBody>
          </Table>
        )}

        <form onSubmit={handleCreate} className="grid gap-2 border-t pt-4" noValidate>
          <FormField id="role-name" label="Nouveau rôle" error={errors.name}>
            <div className="flex gap-2">
              <Input
                id="role-name"
                value={name}
                onChange={(e) => setName(e.target.value)}
                placeholder="Ex. : Organisateur"
              />
              <Button type="submit" disabled={loading || !name.trim()}>
                <Plus aria-hidden="true" />
                Créer
              </Button>
            </div>
          </FormField>
        </form>
      </CardContent>

      <RenameDialog
        key={editing?.name ?? "closed"}
        role={editing}
        onClose={() => setEditing(null)}
        onSaved={onChanged}
      />

      <ConfirmDialog
        open={!!toDelete}
        onOpenChange={(o) => !o && setToDelete(null)}
        title="Supprimer ce rôle ?"
        description={`Le rôle « ${toDelete?.name ?? ""} » sera définitivement supprimé. Il doit n'être attribué à aucun utilisateur.`}
        confirmLabel="Supprimer"
        onConfirm={handleDelete}
      />
    </Card>
  )
}

function RenameDialog({
  role,
  onClose,
  onSaved,
}: {
  role: Role | null
  onClose: () => void
  onSaved: () => Promise<unknown>
}) {
  const [name, setName] = useState(role?.name ?? "")
  const [loading, setLoading] = useState(false)
  const { errors, handleError, reset } = useFormErrors()

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault()
    if (!role) return
    reset()
    setLoading(true)
    try {
      await api(`/api/roles/${encodeURIComponent(role.name)}`, { method: "PUT", body: { name: name.trim() } })
      toast.success(`Rôle renommé en « ${name.trim()} ».`)
      await onSaved()
      onClose()
    } catch (err) {
      handleError(err)
    } finally {
      setLoading(false)
    }
  }

  return (
    <Dialog open={role !== null} onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>Renommer le rôle</DialogTitle>
          <DialogDescription>
            Les utilisateurs gardent ce rôle sous son nouveau nom. Ils devront se reconnecter pour que leur session soit à jour.
          </DialogDescription>
        </DialogHeader>
        <form onSubmit={handleSubmit} className="grid gap-4" noValidate>
          <FormField id="role-rename" label="Nouveau nom" error={errors.name}>
            <Input id="role-rename" value={name} onChange={(e) => setName(e.target.value)} />
          </FormField>
          <DialogFooter>
            <Button type="button" variant="outline" onClick={onClose} disabled={loading}>
              Annuler
            </Button>
            <Button type="submit" disabled={loading || !name.trim() || name.trim() === role?.name}>
              {loading ? "Enregistrement..." : "Enregistrer"}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}

function UserRow({ user, roles, onChanged }: { user: Utilisateur; roles: Role[]; onChanged: () => void }) {
  const [role, setRole] = useState("")
  const [loading, setLoading] = useState(false)
  const [confirmRemove, setConfirmRemove] = useState(false)
  const hasSelected = !!role && user.roles.includes(role)

  async function call(action: "assign" | "remove") {
    const body: RoleAssignment = { email: user.email, role }
    await api(`/api/roles/${action}`, { method: "POST", body })
    toast.success(
      action === "assign"
        ? `Rôle « ${role} » attribué à ${user.email}.`
        : `Rôle « ${role} » retiré de ${user.email}.`,
    )
    setRole("")
    onChanged()
  }

  async function assign() {
    setLoading(true)
    try {
      await call("assign")
    } catch (error) {
      toast.error(getErrorMessage(error))
    } finally {
      setLoading(false)
    }
  }

  async function remove() {
    try {
      await call("remove")
    } catch (error) {
      toast.error(getErrorMessage(error))
      throw error
    }
  }

  return (
    <TableRow>
      <TableCell>
        <p className="font-medium">
          {user.prenom} {user.nom}
        </p>
        <p className="text-xs text-muted-foreground">{user.email}</p>
      </TableCell>
      <TableCell>
        <div className="flex flex-wrap gap-1">
          {user.roles.length === 0 ? (
            <span className="text-xs text-muted-foreground">Aucun</span>
          ) : (
            user.roles.map((r) => (
              <Badge key={r} variant={r === "Admin" ? "default" : "secondary"}>
                {r}
              </Badge>
            ))
          )}
        </div>
      </TableCell>
      <TableCell>
        <div className="flex flex-wrap justify-end gap-2">
          <label htmlFor={`role-${user.id}`} className="sr-only">
            Rôle pour {user.email}
          </label>
          <NativeSelect
            id={`role-${user.id}`}
            value={role}
            onChange={(e) => setRole(e.target.value)}
            className="w-36"
          >
            <option value="">Choisir un rôle</option>
            {roles.map((r) => (
              <option key={r.name} value={r.name}>
                {r.name}
              </option>
            ))}
          </NativeSelect>
          <Button size="sm" onClick={assign} disabled={!role || hasSelected || loading}>
            Attribuer
          </Button>
          <Button size="sm" variant="outline" onClick={() => setConfirmRemove(true)} disabled={!hasSelected || loading}>
            Retirer
          </Button>
        </div>
        <ConfirmDialog
          open={confirmRemove}
          onOpenChange={setConfirmRemove}
          title="Retirer ce rôle ?"
          description={`Le rôle « ${role} » sera retiré de ${user.email}.`}
          confirmLabel="Retirer"
          onConfirm={remove}
        />
      </TableCell>
    </TableRow>
  )
}