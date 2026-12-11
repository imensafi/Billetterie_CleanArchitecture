"use client"

import { useEffect, useId, useState } from "react"
import useSWR from "swr"
import { Banknote, CalendarDays, Gauge, Package, Ticket, TrendingUp } from "lucide-react"
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card"
import { Skeleton } from "@/components/ui/skeleton"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { EventThumb, StatCard, rowStyle } from "@/components/admin/admin-ui"
import { EmptyState, ErrorState, PageHeader, TableSkeleton } from "@/components/states"
import { api, getErrorMessage } from "@/lib/api"
import { getEventCategory } from "@/lib/event-category"
import { formatPrice } from "@/lib/format"
import { useAllEvenements } from "@/lib/hooks"
import { cn } from "@/lib/utils"
import type { Statistiques } from "@/lib/types"

const MAX_EVENTS = 40

/** Taux de remplissage calculé à partir des quantités (indépendant du format renvoyé par l'API). */
function fillRate(s: Pick<Statistiques, "billetsVendus" | "quantiteTotale">) {
  return s.quantiteTotale > 0 ? Math.min((s.billetsVendus / s.quantiteTotale) * 100, 100) : 0
}

function formatPercent(value: number) {
  return `${value.toLocaleString("fr-FR", { maximumFractionDigits: 1 })} %`
}

/** Anime un nombre de 0 jusqu'à sa valeur (désactivé si l'utilisateur réduit les animations). */
function useCountUp(target: number, duration = 900) {
  const [value, setValue] = useState(0)
  useEffect(() => {
    if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
      setValue(target)
      return
    }
    let frame = 0
    const start = performance.now()
    const tick = (now: number) => {
      const progress = Math.min((now - start) / duration, 1)
      setValue(target * (1 - Math.pow(1 - progress, 3)))
      if (progress < 1) frame = requestAnimationFrame(tick)
    }
    frame = requestAnimationFrame(tick)
    return () => cancelAnimationFrame(frame)
  }, [target, duration])
  return value
}

function AnimatedPrice({ value }: { value: number }) {
  return <>{formatPrice(useCountUp(value))}</>
}

function AnimatedInt({ value }: { value: number }) {
  return <>{Math.round(useCountUp(value)).toLocaleString("fr-FR")}</>
}

function AnimatedPercent({ value }: { value: number }) {
  return <>{formatPercent(useCountUp(value))}</>
}

/** Récupère les statistiques de chaque événement (l'API les fournit événement par événement). */
function useAllStatistiques(ids: number[]) {
  return useSWR<Statistiques[]>(ids.length > 0 ? ["statistiques", ...ids] : null, async () => {
    const results = await Promise.allSettled(ids.map((id) => api<Statistiques>(`/api/evenements/${id}/statistiques`)))
    const ok = results.flatMap((r) => (r.status === "fulfilled" ? [r.value] : []))
    if (ok.length === 0) {
      const failed = results.find((r) => r.status === "rejected") as PromiseRejectedResult | undefined
      throw failed?.reason ?? new Error("Statistiques indisponibles.")
    }
    return ok
  })
}

export function StatistiquesAdmin() {
  const { data: evenements, error: evError } = useAllEvenements()
  const ids = (evenements ?? []).slice(0, MAX_EVENTS).map((e) => e.id)
  const { data, error, isLoading } = useAllStatistiques(ids)
  const [selectedId, setSelectedId] = useState<number | null>(null)

  const ranking = [...(data ?? [])].sort((a, b) => b.recettes - a.recettes || b.billetsVendus - a.billetsVendus)
  const selected = ranking.find((s) => s.evenementId === selectedId) ?? ranking[0]

  const totalRecettes = ranking.reduce((sum, s) => sum + s.recettes, 0)
  const totalVendus = ranking.reduce((sum, s) => sum + s.billetsVendus, 0)
  const totalQuantite = ranking.reduce((sum, s) => sum + s.quantiteTotale, 0)
  const tauxGlobal = totalQuantite > 0 ? (totalVendus / totalQuantite) * 100 : 0

  return (
    <div>
      <PageHeader title="Statistiques" description="Recettes et taux de remplissage de vos événements." />

      {evError || error ? (
        <ErrorState message={getErrorMessage(evError ?? error)} />
      ) : !evenements || (ids.length > 0 && (isLoading || !data)) ? (
        <div className="grid gap-6">
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
            {Array.from({ length: 4 }).map((_, i) => (
              <Skeleton key={i} className="h-20 w-full rounded-xl" />
            ))}
          </div>
          <TableSkeleton />
        </div>
      ) : ranking.length === 0 ? (
        <EmptyState title="Aucune statistique" description="Créez des événements et vendez des billets pour voir apparaître les chiffres." />
      ) : (
        <div className="grid gap-6">
          {/* Chiffres clés de tous les événements */}
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
            <StatCard index={0} icon={Banknote} label="Recettes totales" value={<AnimatedPrice value={totalRecettes} />} />
            <StatCard
              index={1}
              icon={Ticket}
              label="Billets vendus"
              value={<AnimatedInt value={totalVendus} />}
              hint={`sur ${totalQuantite.toLocaleString("fr-FR")} en vente`}
            />
            <StatCard index={2} icon={Gauge} label="Remplissage global" value={<AnimatedPercent value={tauxGlobal} />} />
            <StatCard index={3} icon={CalendarDays} label="Événements" value={ranking.length} />
          </div>
          {(evenements?.length ?? 0) > MAX_EVENTS && (
            <p className="text-xs text-muted-foreground">
              Les {MAX_EVENTS} premiers événements sont pris en compte ({evenements?.length} au total).
            </p>
          )}

          <div className="grid gap-6 lg:grid-cols-[1fr_340px] lg:items-start">
            {/* Classement */}
            <Card className="animate-fade-up" style={{ "--delay": "200ms" } as React.CSSProperties}>
              <CardHeader>
                <CardTitle className="flex items-center gap-2">
                  <TrendingUp className="size-4 text-primary" aria-hidden="true" />
                  Classement des événements
                </CardTitle>
                <CardDescription>Triés par recettes. Cliquez sur un événement pour voir le détail.</CardDescription>
              </CardHeader>
              <CardContent>
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead className="w-10">#</TableHead>
                      <TableHead>Événement</TableHead>
                      <TableHead>Recettes</TableHead>
                      <TableHead className="min-w-40">Remplissage</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {ranking.map((s, index) => (
                      <RankingRow
                        key={s.evenementId}
                        stats={s}
                        rank={index + 1}
                        index={index}
                        selected={s.evenementId === selected?.evenementId}
                        onSelect={() => setSelectedId(s.evenementId)}
                      />
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>

            {/* Détail de l'événement choisi */}
            {selected && <DetailCard key={selected.evenementId} stats={selected} />}
          </div>
        </div>
      )}
    </div>
  )
}

const RANK_STYLES = [
  "bg-amber-100 text-amber-700",
  "bg-slate-200 text-slate-700",
  "bg-orange-100 text-orange-700",
]

function RankingRow({
  stats,
  rank,
  index,
  selected,
  onSelect,
}: {
  stats: Statistiques
  rank: number
  index: number
  selected: boolean
  onSelect: () => void
}) {
  const category = getEventCategory({ titre: stats.titre, imageUrl: stats.imageUrl })
  const taux = fillRate(stats)

  return (
    <TableRow
      data-state={selected ? "selected" : undefined}
      className="animate-fade-up cursor-pointer"
      style={rowStyle(index)}
      onClick={onSelect}
    >
      <TableCell>
        <span
          className={cn(
            "flex size-7 items-center justify-center rounded-full text-xs font-bold",
            RANK_STYLES[rank - 1] ?? "bg-muted text-muted-foreground",
          )}
        >
          {rank}
        </span>
      </TableCell>
      <TableCell>
        <button
          type="button"
          onClick={onSelect}
          aria-pressed={selected}
          className="flex items-center gap-3 rounded-md text-left outline-none focus-visible:ring-2 focus-visible:ring-ring"
        >
          <EventThumb category={category} title={stats.titre} className="size-10" />
          <span className="font-semibold">{stats.titre}</span>
        </button>
      </TableCell>
      <TableCell className="font-semibold text-primary">{formatPrice(stats.recettes)}</TableCell>
      <TableCell>
        <div className="grid gap-1">
          <div
            className="h-2 w-full overflow-hidden rounded-full bg-muted"
            role="progressbar"
            aria-valuenow={Math.round(taux)}
            aria-valuemin={0}
            aria-valuemax={100}
            aria-label={`Remplissage de ${stats.titre}`}
          >
            <div
              className="h-full rounded-full bg-gradient-to-r from-primary to-fuchsia-500 transition-all duration-700"
              style={{ width: `${taux}%` }}
            />
          </div>
          <p className="text-xs text-muted-foreground">
            {stats.billetsVendus} / {stats.quantiteTotale} · {formatPercent(taux)}
          </p>
        </div>
      </TableCell>
    </TableRow>
  )
}

/** Jauge circulaire qui se remplit au chargement. */
function FillGauge({ value }: { value: number }) {
  const gradientId = useId()
  const radius = 54
  const circumference = 2 * Math.PI * radius
  const [shown, setShown] = useState(0)

  useEffect(() => {
    const frame = requestAnimationFrame(() => setShown(value))
    return () => cancelAnimationFrame(frame)
  }, [value])

  return (
    <div className="relative mx-auto size-44">
      <svg viewBox="0 0 128 128" className="size-full -rotate-90" role="img" aria-label={`Remplissage : ${formatPercent(value)}`}>
        <defs>
          <linearGradient id={gradientId} x1="0%" y1="0%" x2="100%" y2="100%">
            <stop offset="0%" style={{ stopColor: "var(--primary)" }} />
            <stop offset="100%" stopColor="#d946ef" />
          </linearGradient>
        </defs>
        <circle cx="64" cy="64" r={radius} fill="none" strokeWidth="12" className="stroke-muted" />
        <circle
          cx="64"
          cy="64"
          r={radius}
          fill="none"
          strokeWidth="12"
          strokeLinecap="round"
          stroke={`url(#${gradientId})`}
          strokeDasharray={circumference}
          strokeDashoffset={circumference * (1 - shown / 100)}
          className="transition-[stroke-dashoffset] duration-1000 ease-out"
        />
      </svg>
      <div className="absolute inset-0 flex flex-col items-center justify-center">
        <span className="text-3xl font-extrabold tracking-tight">
          <AnimatedPercent value={value} />
        </span>
        <span className="text-xs text-muted-foreground">remplissage</span>
      </div>
    </div>
  )
}

function DetailCard({ stats }: { stats: Statistiques }) {
  const category = getEventCategory({ titre: stats.titre, imageUrl: stats.imageUrl })
  const taux = fillRate(stats)
  const restants = Math.max(stats.quantiteTotale - stats.billetsVendus, 0)
  const prixMoyen = stats.billetsVendus > 0 ? stats.recettes / stats.billetsVendus : 0

  const rows = [
    { icon: Banknote, label: "Recettes", value: formatPrice(stats.recettes) },
    { icon: Ticket, label: "Billets vendus", value: stats.billetsVendus.toLocaleString("fr-FR") },
    { icon: Package, label: "Billets restants", value: restants.toLocaleString("fr-FR") },
    { icon: TrendingUp, label: "Prix moyen par billet", value: stats.billetsVendus > 0 ? formatPrice(prixMoyen) : "—" },
  ]

  return (
    <Card className="animate-fade-up overflow-hidden pt-0 shadow-lg lg:sticky lg:top-24">
      <div className="h-1.5 bg-gradient-to-r from-primary via-violet-500 to-fuchsia-500" aria-hidden="true" />
      <CardHeader className="pt-4">
        <div className="flex items-center gap-3">
          <EventThumb category={category} title={stats.titre} />
          <div className="min-w-0">
            <CardDescription>Détail de l&apos;événement</CardDescription>
            <CardTitle className="text-lg leading-snug">{stats.titre}</CardTitle>
          </div>
        </div>
      </CardHeader>
      <CardContent className="grid gap-5">
        <FillGauge value={taux} />
        <ul className="grid gap-3">
          {rows.map((row) => (
            <li key={row.label} className="flex items-center justify-between gap-3 text-sm">
              <span className="flex items-center gap-2.5 text-muted-foreground">
                <span className="flex size-8 items-center justify-center rounded-lg bg-primary/10 text-primary">
                  <row.icon className="size-4" aria-hidden="true" />
                </span>
                {row.label}
              </span>
              <span className="font-semibold tabular-nums">{row.value}</span>
            </li>
          ))}
        </ul>
      </CardContent>
    </Card>
  )
}