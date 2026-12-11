"use client"

import { useState } from "react"
import useSWR from "swr"
import { toast } from "sonner"
import { ArrowLeft, Gauge, Package, Plus, ShoppingCart, Ticket } from "lucide-react"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Card, CardContent } from "@/components/ui/card"
import { Dialog, DialogContent, DialogFooter } from "@/components/ui/dialog"
import { Input } from "@/components/ui/input"
import { Skeleton } from "@/components/ui/skeleton"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { DialogHeading, RowActions, StatCard, SubmitButton, rowStyle } from "@/components/admin/admin-ui"
import { ButtonLink } from "@/components/button-link"
import { ConfirmDialog } from "@/components/confirm-dialog"
import { FormField, useFormErrors } from "@/components/form-field"
import { Pagination } from "@/components/pagination"
import { EmptyState, ErrorState, PageHeader, TableSkeleton } from "@/components/states"
import { api, getErrorMessage } from "@/lib/api"
import { formatDateTime, formatPrice } from "@/lib/format"
import { usePaged } from "@/lib/hooks"
import type { EvenementDetail, TypeBillet, TypeBilletCreateInput, TypeBilletUpdateInput } from "@/lib/types"

export function BilletsAdmin({ evenementId }: { evenementId: string }) {
  const { data: evenement, mutate: mutateEvenement } = useSWR<EvenementDetail>(`/api/evenements/${evenementId}`)
  const { data, error, isLoading, mutate, page, setPage } = usePaged<TypeBillet>(
    `/api/evenements/${evenementId}/types-billets`,
  )
  const [editing, setEditing] = useState<TypeBillet | "new" | null>(null)
  const [toDelete, setToDelete] = useState<TypeBillet | null>(null)

  async function refresh() {
    await Promise.all([mutate(), mutateEvenement()])
  }

  async function supprimer() {
    if (!toDelete) return
    try {
      await api(`/api/types-billets/${toDelete.id}`, { method: "DELETE" })
      toast.success("Type de billet supprimé.")
      await refresh()
    } catch (error) {
      toast.error(getErrorMessage(error))
      throw error
    }
  }

  // Chiffres clés calculés sur TOUS les types de billets de l'événement
  const types = evenement?.typesBillets
  const total = types?.reduce((sum, t) => sum + t.quantiteTotale, 0) ?? 0
  const restant = types?.reduce((sum, t) => sum + t.quantiteRestante, 0) ?? 0
  const vendus = total - restant
  const taux = total > 0 ? Math.round((vendus / total) * 100) : 0

  return (
    <div>
      <ButtonLink href="/admin/evenements" variant="ghost" size="sm" className="mb-4 w-fit">
        <ArrowLeft aria-hidden="true" />
        Retour aux événements
      </ButtonLink>
      <PageHeader
        title={evenement ? `Billets – ${evenement.titre}` : "Types de billets"}
        description={
          evenement
            ? `${evenement.lieuNom}, ${evenement.ville} · ${formatDateTime(evenement.dateDebut)}`
            : undefined
        }
        action={
          <Button onClick={() => setEditing("new")}>
            <Plus aria-hidden="true" />
            Nouveau type
          </Button>
        }
      />

      <div className="mb-6 grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        {!types ? (
          Array.from({ length: 4 }).map((_, i) => <Skeleton key={i} className="h-20 w-full rounded-xl" />)
        ) : (
          <>
            <StatCard index={0} icon={Ticket} label="Types de billets" value={types.length} />
            <StatCard index={1} icon={Package} label="Billets en vente" value={total.toLocaleString("fr-FR")} hint={`${restant.toLocaleString("fr-FR")} restant(s)`} />
            <StatCard index={2} icon={ShoppingCart} label="Billets vendus" value={vendus.toLocaleString("fr-FR")} />
            <StatCard index={3} icon={Gauge} label="Remplissage" value={`${taux} %`} />
          </>
        )}
      </div>

      <Card className="animate-fade-up">
        <CardContent>
          {error ? (
            <ErrorState message={getErrorMessage(error)} />
          ) : isLoading || !data ? (
            <TableSkeleton />
          ) : data.items.length === 0 ? (
            <div className="grid gap-4">
              <EmptyState title="Aucun type de billet" description="Ajoutez un type de billet (tarif et quantité) pour cet événement." />
              <div className="flex justify-center">
                <Button onClick={() => setEditing("new")}>
                  <Plus aria-hidden="true" />
                  Ajouter un type de billet
                </Button>
              </div>
            </div>
          ) : (
            <div className="grid gap-4">
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>Type</TableHead>
                    <TableHead>Tarif</TableHead>
                    <TableHead className="min-w-48">Ventes</TableHead>
                    <TableHead>Restant</TableHead>
                    <TableHead className="text-right">Actions</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {data.items.map((tb, index) => {
                    const vendusTb = tb.quantiteTotale - tb.quantiteRestante
                    const pct = tb.quantiteTotale > 0 ? Math.round((vendusTb / tb.quantiteTotale) * 100) : 0
                    return (
                      <TableRow key={tb.id} className="animate-fade-up" style={rowStyle(index)}>
                        <TableCell>
                          <div className="flex items-center gap-3">
                            <span className="flex size-9 shrink-0 items-center justify-center rounded-lg bg-primary/10 text-primary">
                              <Ticket className="size-4" aria-hidden="true" />
                            </span>
                            <span className="font-semibold">{tb.libelle}</span>
                          </div>
                        </TableCell>
                        <TableCell className="font-semibold text-primary">{formatPrice(tb.tarif)}</TableCell>
                        <TableCell>
                          <div className="grid gap-1.5">
                            <div
                              className="h-2 w-full overflow-hidden rounded-full bg-muted"
                              role="progressbar"
                              aria-valuenow={pct}
                              aria-valuemin={0}
                              aria-valuemax={100}
                              aria-label={`${pct} % vendus`}
                            >
                              <div
                                className="h-full rounded-full bg-gradient-to-r from-primary to-fuchsia-500 transition-all duration-700"
                                style={{ width: `${pct}%` }}
                              />
                            </div>
                            <p className="text-xs text-muted-foreground">
                              {vendusTb} / {tb.quantiteTotale} vendus ({pct} %)
                            </p>
                          </div>
                        </TableCell>
                        <TableCell>
                          {tb.quantiteRestante === 0 ? (
                            <Badge variant="destructive">Épuisé</Badge>
                          ) : (
                            <span className="font-medium">{tb.quantiteRestante}</span>
                          )}
                        </TableCell>
                        <TableCell>
                          <RowActions name={tb.libelle} onEdit={() => setEditing(tb)} onDelete={() => setToDelete(tb)} />
                        </TableCell>
                      </TableRow>
                    )
                  })}
                </TableBody>
              </Table>
              <Pagination
                page={page}
                totalPages={data.totalPages}
                totalCount={data.totalCount}
                onPageChange={setPage}
                label="type(s) de billet"
              />
            </div>
          )}
        </CardContent>
      </Card>

      <TypeBilletDialog
        key={editing === "new" ? "new" : (editing?.id ?? "closed")}
        evenementId={Number(evenementId)}
        typeBillet={editing}
        onClose={() => setEditing(null)}
        onSaved={refresh}
      />

      <ConfirmDialog
        open={!!toDelete}
        onOpenChange={(o) => !o && setToDelete(null)}
        title="Supprimer ce type de billet ?"
        description={`Le type « ${toDelete?.libelle ?? ""} » sera définitivement supprimé.`}
        confirmLabel="Supprimer"
        onConfirm={supprimer}
      />
    </div>
  )
}

function TypeBilletDialog({
  evenementId,
  typeBillet,
  onClose,
  onSaved,
}: {
  evenementId: number
  typeBillet: TypeBillet | "new" | null
  onClose: () => void
  onSaved: () => Promise<unknown>
}) {
  const isEdit = typeBillet !== null && typeBillet !== "new"
  const [form, setForm] = useState<TypeBilletUpdateInput>(
    isEdit
      ? { libelle: typeBillet.libelle, tarif: typeBillet.tarif, quantiteTotale: typeBillet.quantiteTotale }
      : { libelle: "", tarif: 0, quantiteTotale: 0 },
  )
  const [loading, setLoading] = useState(false)
  const { errors, handleError, reset } = useFormErrors()

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault()
    reset()
    setLoading(true)
    try {
      if (isEdit) {
        await api(`/api/types-billets/${typeBillet.id}`, { method: "PUT", body: form })
        toast.success("Type de billet modifié.")
      } else {
        const body: TypeBilletCreateInput = { ...form, evenementId }
        await api("/api/types-billets", { method: "POST", body })
        toast.success("Type de billet créé.")
      }
      await onSaved()
      onClose()
    } catch (error) {
      handleError(error)
    } finally {
      setLoading(false)
    }
  }

  const recettePotentielle = form.tarif * form.quantiteTotale

  return (
    <Dialog open={typeBillet !== null} onOpenChange={(o) => !o && onClose()}>
      <DialogContent>
        <DialogHeading
          icon={Ticket}
          title={isEdit ? "Modifier le type de billet" : "Nouveau type de billet"}
          description="La quantité totale ne peut pas dépasser la capacité du lieu."
        />
        <form onSubmit={handleSubmit} className="grid gap-4" noValidate>
          <FormField id="tb-libelle" label="Libellé" error={errors.libelle}>
            <Input
              id="tb-libelle"
              placeholder="Ex. : Standard, VIP"
              value={form.libelle}
              onChange={(e) => setForm({ ...form, libelle: e.target.value })}
            />
          </FormField>
          <div className="grid gap-4 sm:grid-cols-2">
            <FormField id="tb-tarif" label="Tarif (TND)" error={errors.tarif}>
              <Input
                id="tb-tarif"
                type="number"
                min={0}
                step="0.01"
                value={form.tarif}
                onChange={(e) => setForm({ ...form, tarif: Number(e.target.value) })}
              />
            </FormField>
            <FormField id="tb-quantite" label="Quantité totale" error={errors.quantiteTotale}>
              <Input
                id="tb-quantite"
                type="number"
                min={1}
                value={form.quantiteTotale}
                onChange={(e) => setForm({ ...form, quantiteTotale: Number(e.target.value) })}
              />
            </FormField>
          </div>
          {recettePotentielle > 0 && (
            <p className="flex items-center justify-between rounded-lg bg-primary/5 px-3 py-2 text-sm ring-1 ring-primary/10">
              <span className="text-muted-foreground">Recette si tout est vendu</span>
              <span className="font-bold text-primary">{formatPrice(recettePotentielle)}</span>
            </p>
          )}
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