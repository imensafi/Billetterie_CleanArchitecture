"use client"

import Link from "next/link"
import { useState } from "react"
import { toast } from "sonner"
import { CalendarDays, CheckCircle2, Ticket, XCircle } from "lucide-react"
import { Button } from "@/components/ui/button"
import { Card } from "@/components/ui/card"
import { Skeleton } from "@/components/ui/skeleton"
import { ButtonLink } from "@/components/button-link"
import { ConfirmDialog } from "@/components/confirm-dialog"
import { EventImage } from "@/components/evenements/event-image"
import { Pagination } from "@/components/pagination"
import { ErrorState, PageHeader } from "@/components/states"
import { api, getErrorMessage } from "@/lib/api"
import { getEventCategory } from "@/lib/event-category"
import { formatDateTime, formatPrice } from "@/lib/format"
import { usePaged } from "@/lib/hooks"
import { cn } from "@/lib/utils"
import type { Achat } from "@/lib/types"

export function MesBillets() {
  const { data, error, isLoading, mutate, page, setPage } = usePaged<Achat>("/api/achats/mes-achats")
  const [toCancel, setToCancel] = useState<Achat | null>(null)

  async function annuler() {
    if (!toCancel) return
    try {
      await api(`/api/achats/${toCancel.id}`, { method: "DELETE" })
      toast.success("Achat annulé : les billets sont remis en vente.")
      await mutate()
    } catch (error) {
      toast.error(getErrorMessage(error))
      throw error
    }
  }

  return (
    <div>
      <PageHeader
        title="Mes billets"
        description={data ? `${data.totalCount} achat(s) au total` : "Historique de vos achats."}
      />

      {error ? (
        <ErrorState message={getErrorMessage(error)} />
      ) : isLoading || !data ? (
        <div className="grid gap-4">
          {Array.from({ length: 3 }).map((_, i) => (
            <Skeleton key={i} className="h-44 w-full rounded-xl" />
          ))}
        </div>
      ) : data.items.length === 0 ? (
        <div className="animate-fade-up flex flex-col items-center gap-3 rounded-2xl border border-dashed border-primary/30 bg-primary/5 p-12 text-center">
          <span className="flex size-14 items-center justify-center rounded-2xl bg-gradient-to-br from-primary to-fuchsia-500 text-primary-foreground shadow-md">
            <Ticket className="size-7" aria-hidden="true" />
          </span>
          <p className="text-lg font-semibold">Aucun billet pour le moment</p>
          <p className="max-w-sm text-sm text-muted-foreground">
            Parcourez les événements et réservez vos premiers billets en quelques clics.
          </p>
          <ButtonLink href="/evenements">
            <CalendarDays aria-hidden="true" />
            Découvrir les événements
          </ButtonLink>
        </div>
      ) : (
        <div className="grid gap-6">
          <ul key={page} className="grid gap-4">
            {data.items.map((achat, index) => (
              <li
                key={achat.id}
                className="animate-fade-up"
                style={{ "--delay": `${Math.min(index, 8) * 80}ms` } as React.CSSProperties}
              >
                <TicketCard achat={achat} onCancel={() => setToCancel(achat)} />
              </li>
            ))}
          </ul>
          <Pagination
            page={page}
            totalPages={data.totalPages}
            totalCount={data.totalCount}
            onPageChange={setPage}
            label="achat(s)"
          />
        </div>
      )}

      <ConfirmDialog
        open={!!toCancel}
        onOpenChange={(o) => !o && setToCancel(null)}
        title="Annuler cet achat ?"
        description={
          toCancel
            ? `${toCancel.quantite} × ${toCancel.typeBilletLibelle} pour « ${toCancel.evenementTitre} » seront annulés et remis en vente.`
            : ""
        }
        confirmLabel="Annuler l'achat"
        onConfirm={annuler}
      />
    </div>
  )
}

/** Un achat présenté comme un vrai billet : image, informations, puis talon avec le prix et le statut. */
function TicketCard({ achat, onCancel }: { achat: Achat; onCancel: () => void }) {
  const category = getEventCategory({ titre: achat.evenementTitre, imageUrl: achat.imageUrl })
  const confirme = achat.statut === "Confirme"

  return (
    <Card className="group flex-col gap-0 py-0 transition-all duration-300 hover:-translate-y-1 hover:shadow-lg motion-reduce:hover:translate-y-0 sm:flex-row">
      {/* Image */}
      <div className={cn("relative shrink-0 overflow-hidden sm:w-52", !confirme && "opacity-60 grayscale")}>
        <EventImage category={category} title={achat.evenementTitre} className="aspect-auto h-40 sm:absolute sm:inset-0 sm:h-full" />
      </div>

      {/* Informations */}
      <div className="flex min-w-0 flex-1 flex-col justify-center gap-3 p-4 sm:p-5">
        <h2 className="text-lg leading-snug font-semibold text-pretty">
          <Link href={`/evenements/${achat.evenementId}`} className="transition-colors hover:text-primary">
            {achat.evenementTitre}
          </Link>
        </h2>
        <div className="flex flex-wrap items-center gap-2 text-sm">
          <span className="inline-flex items-center gap-1.5 rounded-full bg-primary/10 px-3 py-1 font-medium text-primary">
            <Ticket className="size-3.5" aria-hidden="true" />
            {achat.quantite} × {achat.typeBilletLibelle}
          </span>
        </div>
        <p className="flex items-center gap-2 text-xs text-muted-foreground">
          <CalendarDays className="size-3.5" aria-hidden="true" />
          Acheté le {formatDateTime(achat.dateAchat)}
        </p>
      </div>

      {/* Talon */}
      <div className="relative flex shrink-0 flex-col items-center justify-center gap-3 border-t border-dashed bg-muted/40 p-4 sm:w-52 sm:border-t-0 sm:border-l">
        {/* Encoches du billet */}
        <span className="absolute top-0 left-0 size-4 -translate-x-1/2 -translate-y-1/2 rounded-full border bg-background sm:hidden" aria-hidden="true" />
        <span className="absolute top-0 right-0 size-4 translate-x-1/2 -translate-y-1/2 rounded-full border bg-background sm:hidden" aria-hidden="true" />
        <span className="absolute top-0 left-0 hidden size-4 -translate-x-1/2 -translate-y-1/2 rounded-full border bg-background sm:block" aria-hidden="true" />
        <span className="absolute bottom-0 left-0 hidden size-4 -translate-x-1/2 translate-y-1/2 rounded-full border bg-background sm:block" aria-hidden="true" />

        <div className="text-center">
          <p className="text-xs font-medium text-muted-foreground">Total</p>
          <p className={cn("text-2xl font-extrabold tracking-tight", confirme ? "text-primary" : "text-muted-foreground line-through")}>
            {formatPrice(achat.montantTotal)}
          </p>
        </div>

        {confirme ? (
          <span className="inline-flex items-center gap-1.5 rounded-full bg-emerald-100 px-3 py-1 text-xs font-semibold text-emerald-700">
            <CheckCircle2 className="size-3.5" aria-hidden="true" />
            Confirmé
          </span>
        ) : (
          <span className="inline-flex items-center gap-1.5 rounded-full bg-rose-100 px-3 py-1 text-xs font-semibold text-rose-700">
            <XCircle className="size-3.5" aria-hidden="true" />
            Annulé
          </span>
        )}

        {confirme && (
          <Button
            variant="outline"
            size="sm"
            className="w-full text-destructive transition-colors hover:bg-destructive/10 hover:text-destructive"
            onClick={onCancel}
          >
            Annuler l&apos;achat
          </Button>
        )}
      </div>
    </Card>
  )
}