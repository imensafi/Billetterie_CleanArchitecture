"use client"

import { useState } from "react"
import { usePathname } from "next/navigation"
import useSWR from "swr"
import { toast } from "sonner"
import { ArrowLeft, CalendarDays, Clock, MapPin, Pencil, Plus, Undo2, Zap } from "lucide-react"
import { Badge } from "@/components/ui/badge"
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card"
import { Input } from "@/components/ui/input"
import { Skeleton } from "@/components/ui/skeleton"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { ButtonLink } from "@/components/button-link"
import { AcheterDialog } from "@/components/achats/AcheterDialog"
import { EventImage } from "@/components/evenements/event-image"
import { EmptyState, ErrorState } from "@/components/states"
import { getErrorMessage } from "@/lib/api"
import { useAuth } from "@/lib/auth-context"
import { getEventCategory, type EventCategory } from "@/lib/event-category"
import { formatPrice } from "@/lib/format"
import type { EvenementDetail as EvenementDetailType, TypeBillet } from "@/lib/types"

// ---------- Affichage des dates ----------
const fullDateFmt = new Intl.DateTimeFormat("fr-FR", { weekday: "long", day: "numeric", month: "long", year: "numeric" })
const shortDateFmt = new Intl.DateTimeFormat("fr-FR", { day: "numeric", month: "short" })
const shortDateYearFmt = new Intl.DateTimeFormat("fr-FR", { day: "numeric", month: "short", year: "numeric" })
const monthFmt = new Intl.DateTimeFormat("fr-FR", { month: "short" })
const timeFmt = new Intl.DateTimeFormat("fr-FR", { hour: "2-digit", minute: "2-digit" })

function parseDate(value: string) {
  const d = new Date(value)
  return Number.isNaN(d.getTime()) ? null : d
}

function sameDay(a: Date, b: Date) {
  return a.getFullYear() === b.getFullYear() && a.getMonth() === b.getMonth() && a.getDate() === b.getDate()
}

function capitalize(text: string) {
  return text.charAt(0).toUpperCase() + text.slice(1)
}

// Ex. : « Dimanche 1 novembre 2026 » ou « 1 nov. → 3 nov. 2026 »
function formatEventDate(debut: Date, fin: Date | null) {
  if (!fin || sameDay(debut, fin)) return capitalize(fullDateFmt.format(debut))
  return `${shortDateFmt.format(debut)} → ${shortDateYearFmt.format(fin)}`
}

// Ex. : « 18:00 – 20:00 »
function formatEventTime(debut: Date, fin: Date | null) {
  if (!fin) return timeFmt.format(debut)
  if (sameDay(debut, fin)) return `${timeFmt.format(debut)} – ${timeFmt.format(fin)}`
  return `À partir de ${timeFmt.format(debut)}`
}

function delay(ms: number) {
  return { "--delay": `${ms}ms` } as React.CSSProperties
}

export function EvenementDetail({ id }: { id: string }) {
  const { isAdmin } = useAuth()
  const { data, error, isLoading, mutate } = useSWR<EvenementDetailType>(`/api/evenements/${id}`)

  if (error) return <ErrorState message={getErrorMessage(error)} />
  if (isLoading || !data)
    return (
      <div className="grid gap-6">
        <Skeleton className="h-96 w-full rounded-3xl" />
        <div className="grid gap-6 lg:grid-cols-[1fr_340px]">
          <Skeleton className="h-64 w-full rounded-xl" />
          <Skeleton className="h-72 w-full rounded-xl" />
        </div>
      </div>
    )

  const category = getEventCategory(data)
  const debut = parseDate(data.dateDebut)
  const fin = parseDate(data.dateFin)
  // La vente est fermée dès que l'événement a commencé (règle appliquée aussi par l'API)
  const closed = !!debut && debut.getTime() <= Date.now()
  const disponibles = data.typesBillets.filter((t) => t.quantiteRestante > 0)
  const prixMin = disponibles.length > 0 ? Math.min(...disponibles.map((t) => t.tarif)) : null
  const totalRestant = data.typesBillets.reduce((sum, t) => sum + t.quantiteRestante, 0)

  return (
    <div className="grid gap-6">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <ButtonLink href="/evenements" variant="ghost" size="sm" className="w-fit">
          <ArrowLeft aria-hidden="true" />
          Tous les événements
        </ButtonLink>
        {isAdmin && (
          <div className="flex flex-wrap gap-2">
            <ButtonLink href="/admin/evenements" variant="outline" size="sm">
              <Pencil aria-hidden="true" />
              Modifier l&apos;événement
            </ButtonLink>
            <ButtonLink href={`/admin/evenements/${data.id}/billets`} size="sm">
              <Plus aria-hidden="true" />
              Ajouter / gérer les billets
            </ButtonLink>
          </div>
        )}
      </div>

      <EvenementHero evenement={data} category={category} debut={debut} fin={fin} closed={closed} />

      <div className="grid gap-6 lg:grid-cols-[1fr_340px] lg:items-start">
        <div className="grid gap-6">
          {data.description && (
            <Card className="animate-fade-up" style={delay(150)}>
              <CardHeader>
                <CardTitle>À propos de l&apos;événement</CardTitle>
              </CardHeader>
              <CardContent>
                <p className="leading-relaxed whitespace-pre-line text-muted-foreground">{data.description}</p>
              </CardContent>
            </Card>
          )}

          <Card id="billets" className="animate-fade-up scroll-mt-24" style={delay(250)}>
            <CardHeader>
              <CardTitle>Billets disponibles</CardTitle>
            </CardHeader>
            <CardContent>
              {data.typesBillets.length === 0 ? (
                <div className="grid gap-4">
                  <EmptyState
                    title="Aucun billet disponible pour le moment"
                    description={isAdmin ? "Ajoutez un premier type de billet (tarif et quantité)." : undefined}
                  />
                  {isAdmin && (
                    <div className="flex justify-center">
                      <ButtonLink href={`/admin/evenements/${data.id}/billets`}>
                        <Plus aria-hidden="true" />
                        Ajouter un type de billet
                      </ButtonLink>
                    </div>
                  )}
                </div>
              ) : (
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>Type</TableHead>
                      <TableHead>Prix</TableHead>
                      <TableHead>Restant</TableHead>
                      <TableHead className="text-right">Achat</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {data.typesBillets.map((tb, index) => (
                      <BilletRow key={tb.id} index={index} typeBillet={tb} closed={closed} onPurchased={() => mutate()} />
                    ))}
                  </TableBody>
                </Table>
              )}
            </CardContent>
          </Card>
        </div>

        <aside className="animate-fade-up order-first lg:sticky lg:top-24 lg:order-none" style={delay(200)}>
          <ReservationCard
            evenement={data}
            debut={debut}
            fin={fin}
            closed={closed}
            prixMin={prixMin}
            hasTypes={data.typesBillets.length > 0}
            totalRestant={totalRestant}
          />
        </aside>
      </div>
    </div>
  )
}

/** Grande image de l'événement avec le titre, la catégorie et les infos principales par-dessus. */
function EvenementHero({
  evenement,
  category,
  debut,
  fin,
  closed,
}: {
  evenement: EvenementDetailType
  category: EventCategory
  debut: Date | null
  fin: Date | null
  closed: boolean
}) {
  const CategoryIcon = category.icon

  return (
    <section className="animate-fade-up relative isolate overflow-hidden rounded-3xl shadow-xl">
      <EventImage category={category} title={evenement.titre} className="aspect-auto h-80 sm:h-[26rem]" />
      <div className="absolute inset-0 bg-gradient-to-t from-black/80 via-black/30 to-black/10" aria-hidden="true" />

      {debut && (
        <div
          className="absolute top-5 right-5 flex w-16 flex-col items-center rounded-2xl bg-white/95 py-2 text-center leading-none shadow-lg"
          aria-hidden="true"
        >
          <span className="text-[11px] font-bold tracking-wider text-primary uppercase">
            {monthFmt.format(debut).replace(".", "")}
          </span>
          <span className="mt-1 text-2xl font-bold text-slate-900">{debut.getDate()}</span>
        </div>
      )}

      <div className="absolute inset-x-0 bottom-0 grid gap-4 p-6 text-white sm:p-8">
        <div className="flex flex-wrap items-center gap-2">
          <span className="flex w-fit items-center gap-1.5 rounded-full bg-white/95 px-3 py-1 text-xs font-semibold text-slate-800 shadow-sm">
            <CategoryIcon className={`size-3.5 ${category.accent}`} aria-hidden="true" />
            {category.label}
          </span>
          {closed && (
            <span className="rounded-full bg-black/50 px-3 py-1 text-xs font-semibold ring-1 ring-white/30 backdrop-blur">
              Vente fermée
            </span>
          )}
        </div>
        <h1 className="text-3xl font-extrabold tracking-tight text-balance drop-shadow-md sm:text-5xl">
          {evenement.titre}
        </h1>
        <ul className="flex flex-wrap gap-2 text-sm">
          {debut && (
            <>
              <li className="flex items-center gap-2 rounded-full bg-white/15 px-3 py-1.5 ring-1 ring-white/25 backdrop-blur">
                <CalendarDays className="size-4" aria-hidden="true" />
                {formatEventDate(debut, fin)}
              </li>
              <li className="flex items-center gap-2 rounded-full bg-white/15 px-3 py-1.5 ring-1 ring-white/25 backdrop-blur">
                <Clock className="size-4" aria-hidden="true" />
                {formatEventTime(debut, fin)}
              </li>
            </>
          )}
          <li className="flex items-center gap-2 rounded-full bg-white/15 px-3 py-1.5 ring-1 ring-white/25 backdrop-blur">
            <MapPin className="size-4" aria-hidden="true" />
            {evenement.lieuNom}, {evenement.ville}
          </li>
        </ul>
      </div>
    </section>
  )
}

function InfoRow({
  icon: Icon,
  label,
  value,
  hint,
}: {
  icon: React.ElementType
  label: string
  value: string
  hint?: string
}) {
  return (
    <div className="flex items-start gap-3">
      <span className="flex size-9 shrink-0 items-center justify-center rounded-lg bg-primary/10 text-primary">
        <Icon className="size-4" aria-hidden="true" />
      </span>
      <div className="min-w-0">
        <p className="text-xs font-medium text-muted-foreground">{label}</p>
        <p className="text-sm font-semibold text-pretty">{value}</p>
        {hint && <p className="text-xs text-muted-foreground">{hint}</p>}
      </div>
    </div>
  )
}

/** Carte « Date et heure » avec le prix et le bouton qui mène aux billets. */
function ReservationCard({
  evenement,
  debut,
  fin,
  closed,
  prixMin,
  hasTypes,
  totalRestant,
}: {
  evenement: EvenementDetailType
  debut: Date | null
  fin: Date | null
  closed: boolean
  prixMin: number | null
  hasTypes: boolean
  totalRestant: number
}) {
  return (
    <Card className="overflow-hidden pt-0 shadow-lg">
      <div className="h-1.5 bg-gradient-to-r from-primary via-violet-500 to-fuchsia-500" aria-hidden="true" />
      <CardHeader className="pt-4">
        <CardTitle className="text-lg">Date et heure</CardTitle>
      </CardHeader>
      <CardContent className="grid gap-5">
        <div className="grid gap-4">
          {debut ? (
            <>
              <InfoRow icon={CalendarDays} label="Date" value={formatEventDate(debut, fin)} />
              <InfoRow icon={Clock} label="Horaire" value={formatEventTime(debut, fin)} />
            </>
          ) : (
            <InfoRow icon={CalendarDays} label="Date" value={evenement.dateDebut} />
          )}
          <InfoRow icon={MapPin} label="Lieu" value={evenement.lieuNom ?? "—"} hint={evenement.ville} />
        </div>

        <div className="rounded-xl bg-primary/5 p-4 ring-1 ring-primary/10">
          {!hasTypes ? (
            <p className="text-sm text-muted-foreground">Les billets seront bientôt disponibles.</p>
          ) : prixMin === null ? (
            <p className="text-sm font-semibold text-destructive">Complet : plus aucun billet disponible.</p>
          ) : (
            <>
              <p className="text-xs font-medium text-muted-foreground">À partir de</p>
              <p className="text-3xl font-extrabold tracking-tight text-primary">{formatPrice(prixMin)}</p>
              <p className="text-xs text-muted-foreground">{totalRestant} billet(s) restant(s)</p>
            </>
          )}
        </div>
      
              
        <ul className="grid gap-2 text-xs text-muted-foreground">
          <li className="flex items-center gap-2">
            <Zap className="size-3.5 text-primary" aria-hidden="true" />
            Réservation instantanée
          </li>
          <li className="flex items-center gap-2">
            <Undo2 className="size-3.5 text-primary" aria-hidden="true" />
            Annulation possible avant le début de l&apos;événement
          </li>
        </ul>
      </CardContent>
    </Card>
  )
}

/** Une ligne du tableau des billets : quantité + bouton « Acheter » qui ouvre la fenêtre de paiement. */
function BilletRow({
  typeBillet,
  index,
  closed,
  onPurchased,
}: {
  typeBillet: TypeBillet
  index: number
  closed: boolean
  onPurchased: () => void
}) {
  const { user, isSpectateur, isAdmin } = useAuth()
  const pathname = usePathname()
  const [quantite, setQuantite] = useState(1)
  const epuise = typeBillet.quantiteRestante <= 0

  return (
    <TableRow className="animate-fade-up" style={delay(350 + index * 80)}>
      <TableCell className="font-medium">{typeBillet.libelle}</TableCell>
      <TableCell className="font-semibold text-primary">{formatPrice(typeBillet.tarif)}</TableCell>
      <TableCell>
        {epuise ? (
          <Badge variant="destructive">Épuisé</Badge>
        ) : (
          `${typeBillet.quantiteRestante} / ${typeBillet.quantiteTotale}`
        )}
      </TableCell>
      <TableCell className="text-right">
        {!user ? (
          <ButtonLink href={`/login?redirect=${encodeURIComponent(pathname)}`} size="sm" variant="outline">
            Connectez-vous pour acheter
          </ButtonLink>
        ) : isSpectateur ? (
          <div className="flex items-center justify-end gap-2">
            <label htmlFor={`qte-${typeBillet.id}`} className="sr-only">
              Quantité pour {typeBillet.libelle}
            </label>
            <Input
              id={`qte-${typeBillet.id}`}
              type="number"
              min={1}
              max={Math.max(typeBillet.quantiteRestante, 1)}
              value={quantite}
              disabled={epuise || closed}
              onChange={(e) => setQuantite(Math.max(1, Number(e.target.value) || 1))}
              className="w-20"
            />
            <AcheterDialog
              size="sm"
              typeBilletId={typeBillet.id}
              quantite={quantite}
              libelle={typeBillet.libelle}
              total={formatPrice(typeBillet.tarif * quantite)}
              disabled={epuise || closed}
              label={closed ? "Vente fermée" : epuise ? "Épuisé" : "Acheter"}
              onPurchased={() => {
                toast.success("Achat enregistré")
                setQuantite(1)
                onPurchased() // recharge l'événement : le stock affiché est mis à jour
              }}
            />
          </div>
        ) : (
          <span className="text-xs text-muted-foreground">
            {isAdmin ? "Compte administrateur" : "Réservé aux spectateurs"}
          </span>
        )}
      </TableCell>
    </TableRow>
  )
}