"use client"

import { useState } from "react"
import { useSWRConfig } from "swr"
import { toast } from "sonner"
import { MapPin, Plus, Users } from "lucide-react"
import { Button } from "@/components/ui/button"
import { Card, CardContent } from "@/components/ui/card"
import { Dialog, DialogContent, DialogFooter } from "@/components/ui/dialog"
import { Input } from "@/components/ui/input"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { DialogHeading, RowActions, SubmitButton, rowStyle } from "@/components/admin/admin-ui"
import { ConfirmDialog } from "@/components/confirm-dialog"
import { FormField, useFormErrors } from "@/components/form-field"
import { Pagination } from "@/components/pagination"
import { EmptyState, ErrorState, PageHeader, TableSkeleton } from "@/components/states"
import { api, getErrorMessage } from "@/lib/api"
import { usePaged } from "@/lib/hooks"
import type { Lieu, LieuInput } from "@/lib/types"

const EMPTY: LieuInput = { nom: "", adresse: "", ville: "", capacite: 0 }

export function LieuxAdmin() {
  const { mutate: globalMutate } = useSWRConfig()
  const { data, error, isLoading, mutate, page, setPage } = usePaged<Lieu>("/api/lieux")
  const [editing, setEditing] = useState<Lieu | "new" | null>(null)
  const [toDelete, setToDelete] = useState<Lieu | null>(null)

  async function refresh() {
    await Promise.all([mutate(), globalMutate("all:/api/lieux")])
  }

  async function supprimer() {
    if (!toDelete) return
    try {
      await api(`/api/lieux/${toDelete.id}`, { method: "DELETE" })
      toast.success("Lieu supprimé.")
      await refresh()
    } catch (error) {
      toast.error(getErrorMessage(error))
      throw error
    }
  }

  return (
    <div>
      <PageHeader
        title="Lieux"
        description="Gérez les salles et lieux d'événements."
        action={
          <Button onClick={() => setEditing("new")}>
            <Plus aria-hidden="true" />
            Nouveau lieu
          </Button>
        }
      />
      <Card className="animate-fade-up">
        <CardContent>
          {error ? (
            <ErrorState message={getErrorMessage(error)} />
          ) : isLoading || !data ? (
            <TableSkeleton />
          ) : data.items.length === 0 ? (
            <div className="grid gap-4">
              <EmptyState title="Aucun lieu" description="Créez votre premier lieu pour pouvoir ajouter des événements." />
              <div className="flex justify-center">
                <Button onClick={() => setEditing("new")}>
                  <Plus aria-hidden="true" />
                  Créer un lieu
                </Button>
              </div>
            </div>
          ) : (
            <div className="grid gap-4">
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>Lieu</TableHead>
                    <TableHead>Ville</TableHead>
                    <TableHead>Capacité</TableHead>
                    <TableHead className="text-right">Actions</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {data.items.map((l, index) => (
                    <TableRow key={l.id} className="animate-fade-up" style={rowStyle(index)}>
                      <TableCell>
                        <div className="flex items-center gap-3">
                          <span className="flex size-10 shrink-0 items-center justify-center rounded-lg bg-primary/10 text-primary">
                            <MapPin className="size-5" aria-hidden="true" />
                          </span>
                          <div className="min-w-0">
                            <p className="font-semibold">{l.nom}</p>
                            <p className="text-xs text-muted-foreground">{l.adresse}</p>
                          </div>
                        </div>
                      </TableCell>
                      <TableCell>
                        <span className="rounded-full bg-secondary px-3 py-1 text-xs font-medium text-secondary-foreground">
                          {l.ville}
                        </span>
                      </TableCell>
                      <TableCell>
                        <span className="inline-flex items-center gap-1.5 font-medium">
                          <Users className="size-4 text-primary" aria-hidden="true" />
                          {l.capacite.toLocaleString("fr-FR")} places
                        </span>
                      </TableCell>
                      <TableCell>
                        <RowActions name={l.nom} onEdit={() => setEditing(l)} onDelete={() => setToDelete(l)} />
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
              <Pagination
                page={page}
                totalPages={data.totalPages}
                totalCount={data.totalCount}
                onPageChange={setPage}
                label="lieu(x)"
              />
            </div>
          )}
        </CardContent>
      </Card>

      <LieuDialog
        key={editing === "new" ? "new" : (editing?.id ?? "closed")}
        lieu={editing}
        onClose={() => setEditing(null)}
        onSaved={refresh}
      />

      <ConfirmDialog
        open={!!toDelete}
        onOpenChange={(o) => !o && setToDelete(null)}
        title="Supprimer ce lieu ?"
        description={`Le lieu « ${toDelete?.nom ?? ""} » sera définitivement supprimé.`}
        confirmLabel="Supprimer"
        onConfirm={supprimer}
      />
    </div>
  )
}

function LieuDialog({
  lieu,
  onClose,
  onSaved,
}: {
  lieu: Lieu | "new" | null
  onClose: () => void
  onSaved: () => Promise<unknown>
}) {
  const isEdit = lieu !== null && lieu !== "new"
  const [form, setForm] = useState<LieuInput>(
    isEdit ? { nom: lieu.nom, adresse: lieu.adresse, ville: lieu.ville, capacite: lieu.capacite } : EMPTY,
  )
  const [loading, setLoading] = useState(false)
  const { errors, handleError, reset } = useFormErrors()

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault()
    reset()
    setLoading(true)
    try {
      if (isEdit) {
        await api(`/api/lieux/${lieu.id}`, { method: "PUT", body: form })
        toast.success("Lieu modifié.")
      } else {
        await api("/api/lieux", { method: "POST", body: form })
        toast.success("Lieu créé.")
      }
      await onSaved()
      onClose()
    } catch (error) {
      handleError(error)
    } finally {
      setLoading(false)
    }
  }

  return (
    <Dialog open={lieu !== null} onOpenChange={(o) => !o && onClose()}>
      <DialogContent>
        <DialogHeading
          icon={MapPin}
          title={isEdit ? "Modifier le lieu" : "Nouveau lieu"}
          description="Renseignez les informations du lieu."
        />
        <form onSubmit={handleSubmit} className="grid gap-4" noValidate>
          <FormField id="lieu-nom" label="Nom" error={errors.nom}>
            <Input id="lieu-nom" value={form.nom} onChange={(e) => setForm({ ...form, nom: e.target.value })} />
          </FormField>
          <FormField id="lieu-adresse" label="Adresse" error={errors.adresse}>
            <Input
              id="lieu-adresse"
              value={form.adresse}
              onChange={(e) => setForm({ ...form, adresse: e.target.value })}
            />
          </FormField>
          <div className="grid gap-4 sm:grid-cols-2">
            <FormField id="lieu-ville" label="Ville" error={errors.ville}>
              <Input id="lieu-ville" value={form.ville} onChange={(e) => setForm({ ...form, ville: e.target.value })} />
            </FormField>
            <FormField id="lieu-capacite" label="Capacité (places)" error={errors.capacite}>
              <Input
                id="lieu-capacite"
                type="number"
                min={1}
                value={form.capacite}
                onChange={(e) => setForm({ ...form, capacite: Number(e.target.value) })}
              />
            </FormField>
          </div>
          <DialogFooter>
            <Button type="button" variant="outline" onClick={onClose} disabled={loading}>
              Annuler
            </Button>
            <SubmitButton loading={loading} />
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}