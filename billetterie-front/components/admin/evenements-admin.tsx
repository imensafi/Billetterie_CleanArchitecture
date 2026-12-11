"use client"

import { useState } from "react"
import { useSWRConfig } from "swr"
import { toast } from "sonner"
import { CalendarDays, Clock, Eye, Plus, Ticket } from "lucide-react"
import { Button } from "@/components/ui/button"
import { Card, CardContent } from "@/components/ui/card"
import { Dialog, DialogContent, DialogFooter } from "@/components/ui/dialog"
import { Input } from "@/components/ui/input"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { Textarea } from "@/components/ui/textarea"
import { DialogHeading, EventThumb, RowActions, SubmitButton, rowStyle } from "@/components/admin/admin-ui"
import { ButtonLink } from "@/components/button-link"
import { ConfirmDialog } from "@/components/confirm-dialog"
import { FormField, NativeSelect, useFormErrors } from "@/components/form-field"
import { Pagination } from "@/components/pagination"
import { EmptyState, ErrorState, PageHeader, TableSkeleton } from "@/components/states"
import { api, getErrorMessage } from "@/lib/api"
import { getEventCategory } from "@/lib/event-category"
import { fromDateTimeLocal, toDateTimeLocal } from "@/lib/format"
import { useAllLieux, usePaged } from "@/lib/hooks"
import { useAllArtistes } from "@/lib/use-artistes"
import { cn } from "@/lib/utils"
import type { Evenement, EvenementInput } from "@/lib/types"

const dayFmt = new Intl.DateTimeFormat("fr-FR", { day: "numeric", month: "short", year: "numeric" })
const timeFmt = new Intl.DateTimeFormat("fr-FR", { hour: "2-digit", minute: "2-digit" })

/** Statut calculé à partir des dates : à venir, en cours ou terminé. */
function getStatus(debut: Date, fin: Date) {
  const now = Date.now()
  if (now < debut.getTime()) return { label: "À venir", className: "bg-primary/10 text-primary" }
  if (now <= fin.getTime()) return { label: "En cours", className: "bg-emerald-100 text-emerald-700" }
  return { label: "Terminé", className: "bg-muted text-muted-foreground" }
}

export function EvenementsAdmin() {
  const { mutate: globalMutate } = useSWRConfig()
  const { data, error, isLoading, mutate, page, setPage } = usePaged<Evenement>("/api/evenements")
  const [editing, setEditing] = useState<Evenement | "new" | null>(null)
  const [toDelete, setToDelete] = useState<Evenement | null>(null)

  async function refresh() {
    await Promise.all([mutate(), globalMutate("all:/api/evenements")])
  }

  async function supprimer() {
    if (!toDelete) return
    try {
      await api(`/api/evenements/${toDelete.id}`, { method: "DELETE" })
      toast.success("Événement supprimé.")
      await refresh()
    } catch (error) {
      toast.error(getErrorMessage(error))
      throw error
    }
  }

  return (
    <div>
      <PageHeader
        title="Événements"
        description="Créez et gérez les événements."
        action={
          <Button onClick={() => setEditing("new")}>
            <Plus aria-hidden="true" />
            Nouvel événement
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
              <EmptyState title="Aucun événement" description="Créez votre premier événement (un lieu est nécessaire)." />
              <div className="flex justify-center">
                <Button onClick={() => setEditing("new")}>
                  <Plus aria-hidden="true" />
                  Créer un événement
                </Button>
              </div>
            </div>
          ) : (
            <div className="grid gap-4">
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>Événement</TableHead>
                    <TableHead>Lieu</TableHead>
                    <TableHead>Date</TableHead>
                    <TableHead>Statut</TableHead>
                    <TableHead className="text-right">Actions</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {data.items.map((ev, index) => (
                    <EvenementRow
                      key={ev.id}
                      evenement={ev}
                      index={index}
                      onEdit={() => setEditing(ev)}
                      onDelete={() => setToDelete(ev)}
                    />
                  ))}
                </TableBody>
              </Table>
              <Pagination
                page={page}
                totalPages={data.totalPages}
                totalCount={data.totalCount}
                onPageChange={setPage}
                label="événement(s)"
              />
            </div>
          )}
        </CardContent>
      </Card>

      <EvenementDialog
        key={editing === "new" ? "new" : (editing?.id ?? "closed")}
        evenement={editing}
        onClose={() => setEditing(null)}
        onSaved={refresh}
      />

      <ConfirmDialog
        open={!!toDelete}
        onOpenChange={(o) => !o && setToDelete(null)}
        title="Supprimer cet événement ?"
        description={`L'événement « ${toDelete?.titre ?? ""} » sera définitivement supprimé.`}
        confirmLabel="Supprimer"
        onConfirm={supprimer}
      />
    </div>
  )
}

function EvenementRow({
  evenement: ev,
  index,
  onEdit,
  onDelete,
}: {
  evenement: Evenement
  index: number
  onEdit: () => void
  onDelete: () => void
}) {
  const category = getEventCategory(ev)
  const debut = new Date(ev.dateDebut)
  const fin = new Date(ev.dateFin)
  const validDates = !Number.isNaN(debut.getTime()) && !Number.isNaN(fin.getTime())
  const status = validDates ? getStatus(debut, fin) : null

  return (
    <TableRow className="animate-fade-up" style={rowStyle(index)}>
      <TableCell>
        <div className="flex items-center gap-3">
          <EventThumb category={category} title={ev.titre} />
          <div className="min-w-0">
            <p className="font-semibold">{ev.titre}</p>
            <p className="text-xs text-muted-foreground">
              {category.label}
              {ev.artisteNom ? ` · ${ev.artisteNom}` : ""}
            </p>
          </div>
        </div>
      </TableCell>
      <TableCell>
        <p className="font-medium">{ev.lieuNom}</p>
        <p className="text-xs text-muted-foreground">{ev.ville}</p>
      </TableCell>
      <TableCell>
        {validDates ? (
          <>
            <p className="flex items-center gap-1.5 font-medium">
              <CalendarDays className="size-3.5 text-primary" aria-hidden="true" />
              {dayFmt.format(debut)}
            </p>
            <p className="flex items-center gap-1.5 text-xs text-muted-foreground">
              <Clock className="size-3.5" aria-hidden="true" />
              {timeFmt.format(debut)} – {timeFmt.format(fin)}
            </p>
          </>
        ) : (
          "—"
        )}
      </TableCell>
      <TableCell>
        {status && (
          <span className={cn("inline-flex rounded-full px-3 py-1 text-xs font-semibold", status.className)}>
            {status.label}
          </span>
        )}
      </TableCell>
      <TableCell>
        <RowActions name={ev.titre} onEdit={onEdit} onDelete={onDelete}>
          <ButtonLink
            href={`/evenements/${ev.id}`}
            variant="ghost"
            size="icon-sm"
            aria-label={`Voir la page de ${ev.titre}`}
            title="Voir la page publique"
            className="transition-colors hover:bg-primary/10 hover:text-primary"
          >
            <Eye aria-hidden="true" />
          </ButtonLink>
          <ButtonLink href={`/admin/evenements/${ev.id}/billets`} variant="outline" size="sm">
            <Ticket aria-hidden="true" />
            Billets
          </ButtonLink>
        </RowActions>
      </TableCell>
    </TableRow>
  )
}

interface FormState {
  titre: string
  description: string
  dateDebut: string
  dateFin: string
  lieuId: string
  artisteId: string
}

function EvenementDialog({
  evenement,
  onClose,
  onSaved,
}: {
  evenement: Evenement | "new" | null
  onClose: () => void
  onSaved: () => Promise<unknown>
}) {
  const isEdit = evenement !== null && evenement !== "new"
  const { data: lieux } = useAllLieux()
  const { data: artistes } = useAllArtistes()
  const [form, setForm] = useState<FormState>(
    isEdit
      ? {
          titre: evenement.titre,
          description: evenement.description,
          dateDebut: toDateTimeLocal(evenement.dateDebut),
          dateFin: toDateTimeLocal(evenement.dateFin),
          lieuId: String(evenement.lieuId),
          artisteId: evenement.artisteId ? String(evenement.artisteId) : "",
        }
      : { titre: "", description: "", dateDebut: "", dateFin: "", lieuId: "", artisteId: "" },
  )
  const [loading, setLoading] = useState(false)
  const { errors, setErrors, handleError, reset } = useFormErrors()

  // Aperçu de la catégorie et de l'image qui seront utilisées pour cet événement
  const selectedArtiste = artistes?.find((a) => String(a.id) === form.artisteId)
  const preview =
    form.titre.trim() || selectedArtiste
      ? getEventCategory({
          titre: form.titre || selectedArtiste?.nom || "",
          description: form.description,
          imageUrl: selectedArtiste?.imageUrl,
        })
      : null

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault()
    reset()
    if (form.dateDebut && form.dateFin && form.dateFin <= form.dateDebut) {
      setErrors({ dateFin: ["La date de fin doit être postérieure à la date de début."] })
      return
    }
    const body: EvenementInput = {
      titre: form.titre,
      description: form.description,
      dateDebut: form.dateDebut ? fromDateTimeLocal(form.dateDebut) : "",
      dateFin: form.dateFin ? fromDateTimeLocal(form.dateFin) : "",
      lieuId: Number(form.lieuId) || 0,
      artisteId: form.artisteId ? Number(form.artisteId) : null,
    }
    setLoading(true)
    try {
      if (isEdit) {
        await api(`/api/evenements/${evenement.id}`, { method: "PUT", body })
        toast.success("Événement modifié.")
      } else {
        await api("/api/evenements", { method: "POST", body })
        toast.success("Événement créé.")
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
    <Dialog open={evenement !== null} onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="sm:max-w-lg">
        <DialogHeading
          icon={CalendarDays}
          title={isEdit ? "Modifier l'événement" : "Nouvel événement"}
          description="Renseignez les informations de l'événement."
        />
        <form onSubmit={handleSubmit} className="grid gap-4" noValidate>
          <FormField id="ev-titre" label="Titre" error={errors.titre}>
            <Input id="ev-titre" value={form.titre} onChange={(e) => setForm({ ...form, titre: e.target.value })} />
          </FormField>

          <FormField
            id="ev-artiste"
            label="Artiste (facultatif)"
            error={errors.artisteId}
            hint="Sa photo illustrera l'événement. Les artistes se gèrent dans Administration → Artistes."
          >
            <NativeSelect
              id="ev-artiste"
              value={form.artisteId}
              onChange={(e) => setForm({ ...form, artisteId: e.target.value })}
            >
              <option value="">Aucun artiste</option>
              {artistes?.map((a) => (
                <option key={a.id} value={a.id}>
                  {a.nom}
                </option>
              ))}
            </NativeSelect>
          </FormField>

          {preview && (
            <div className="flex items-center gap-3 rounded-xl bg-primary/5 p-3 ring-1 ring-primary/10" aria-live="polite">
              <EventThumb category={preview} title={form.titre || selectedArtiste?.nom || ""} />
              <div className="min-w-0 text-sm">
                <p className="font-semibold">Catégorie : {preview.label}</p>
                <p className="text-xs text-muted-foreground">
                  {preview.photo
                    ? `Photo de ${selectedArtiste?.nom ?? "l'artiste"} utilisée.`
                    : "Illustration de la catégorie (aucune photo d'artiste)."}
                </p>
              </div>
            </div>
          )}

          <FormField id="ev-description" label="Description" error={errors.description}>
            <Textarea
              id="ev-description"
              rows={4}
              value={form.description}
              onChange={(e) => setForm({ ...form, description: e.target.value })}
            />
          </FormField>
          <FormField id="ev-lieu" label="Lieu" error={errors.lieuId}>
            <NativeSelect
              id="ev-lieu"
              value={form.lieuId}
              onChange={(e) => setForm({ ...form, lieuId: e.target.value })}
            >
              <option value="">Sélectionnez un lieu</option>
              {lieux?.map((l) => (
                <option key={l.id} value={l.id}>
                  {l.nom} – {l.ville} ({l.capacite} places)
                </option>
              ))}
            </NativeSelect>
          </FormField>
          <div className="grid gap-4 sm:grid-cols-2">
            <FormField id="ev-debut" label="Date de début" error={errors.dateDebut}>
              <Input
                id="ev-debut"
                type="datetime-local"
                value={form.dateDebut}
                onChange={(e) => setForm({ ...form, dateDebut: e.target.value })}
              />
            </FormField>
            <FormField id="ev-fin" label="Date de fin" error={errors.dateFin}>
              <Input
                id="ev-fin"
                type="datetime-local"
                value={form.dateFin}
                min={form.dateDebut || undefined}
                onChange={(e) => setForm({ ...form, dateFin: e.target.value })}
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