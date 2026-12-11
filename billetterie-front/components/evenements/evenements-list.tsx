"use client"

import Link from "next/link"
import { useState } from "react"
import { ArrowRight, Clock, MapPin, SearchX, X } from "lucide-react"
import { Button } from "@/components/ui/button"
import { Card, CardFooter } from "@/components/ui/card"
import { Skeleton } from "@/components/ui/skeleton"
import { ButtonLink } from "@/components/button-link"
import { EventImage } from "@/components/evenements/event-image"
import { EvenementsHero, EvenementsSearchPanel } from "@/components/evenements/evenements-hero"
import { Pagination } from "@/components/pagination"
import { EmptyState, ErrorState } from "@/components/states"
import { getErrorMessage } from "@/lib/api"
import { useAuth } from "@/lib/auth-context"
import { getEventCategory } from "@/lib/event-category"
import { PAGE_SIZE, useAllLieux, usePaged } from "@/lib/hooks"
import { matchesTitle, useDebouncedValue, useEvenementsRecherche } from "@/lib/use-evenements-search"
import { cn } from "@/lib/utils"
import type { Evenement } from "@/lib/types"

export function EvenementsList() {
  const { isAdmin } = useAuth()
  const [q, setQ] = useState("")
  const [date, setDate] = useState("")
  const [lieuId, setLieuId] = useState("")
  const [searchPage, setSearchPage] = useState(1)
  const { data: lieux } = useAllLieux()

  // Sans recherche par nom : pagination faite par l'API.
  // Avec une recherche par nom : l'API n'a pas ce filtre, on filtre donc côté navigateur.
  const search = useDebouncedValue(q.trim(), 250)
  const searching = search.length > 0

  const paged = usePaged<Evenement>(searching ? null : "/api/evenements", {
    date: date || undefined,
    lieuId: lieuId || undefined,
  })
  const found = useEvenementsRecherche(searching, { date, lieuId })

  const filtered = searching && found.data ? found.data.filter((e) => matchesTitle(e.titre, search)) : []
  const searchTotalPages = Math.max(Math.ceil(filtered.length / PAGE_SIZE), 1)
  const currentSearchPage = Math.min(searchPage, searchTotalPages)

  const view = searching
    ? {
        items: found.data ? filtered.slice((currentSearchPage - 1) * PAGE_SIZE, currentSearchPage * PAGE_SIZE) : undefined,
        page: currentSearchPage,
        totalPages: searchTotalPages,
        totalCount: filtered.length,
        error: found.error,
        loading: found.isLoading || !found.data,
        refreshing: found.isValidating,
        setPage: setSearchPage,
      }
    : {
        items: paged.data?.items,
        page: paged.data?.page ?? 1,
        totalPages: paged.data?.totalPages ?? 1,
        totalCount: paged.data?.totalCount ?? 0,
        error: paged.error,
        loading: paged.isLoading || !paged.data,
        refreshing: paged.isValidating,
        setPage: paged.setPage,
      }

  const hasFilters = !!q || !!date || !!lieuId

  function resetFilters() {
    setQ("")
    setDate("")
    setLieuId("")
    setSearchPage(1)
    paged.setPage(1)
  }

  function changeFilter(setter: (value: string) => void) {
    return (value: string) => {
      setter(value)
      setSearchPage(1)
      paged.setPage(1)
    }
  }

  return (
    <div>
      <EvenementsHero isAdmin={isAdmin} totalCount={!hasFilters ? paged.data?.totalCount : undefined} />

      <EvenementsSearchPanel
        q={q}
        date={date}
        lieuId={lieuId}
        lieux={lieux}
        onQChange={changeFilter(setQ)}
        onDateChange={changeFilter(setDate)}
        onLieuChange={changeFilter(setLieuId)}
        onReset={resetFilters}
      />

      <div className="mt-10 mb-5 flex flex-wrap items-end justify-between gap-2">
        <h2 className="text-2xl font-bold tracking-tight">Les événements</h2>
        {!view.loading && !view.error && (
          <p className="text-sm text-muted-foreground" aria-live="polite">
            {view.totalCount} résultat(s)
          </p>
        )}
      </div>

      {view.error ? (
        <ErrorState message={getErrorMessage(view.error)} />
      ) : view.loading ? (
        <div className="grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
          {Array.from({ length: 6 }).map((_, i) => (
            <Skeleton key={i} className="h-96 w-full rounded-xl" />
          ))}
        </div>
      ) : !view.items || view.items.length === 0 ? (
        <div className="grid gap-4">
          {hasFilters ? (
            <div className="flex flex-col items-center gap-3 rounded-xl border border-dashed border-primary/30 bg-primary/5 p-10 text-center">
              <SearchX className="size-9 text-primary/60" aria-hidden="true" />
              <p className="font-medium">
                {search ? `Aucun événement ne correspond à « ${search} »` : "Aucun événement trouvé"}
              </p>
              <p className="text-sm text-muted-foreground">Essayez de modifier ou de supprimer vos filtres.</p>
              <Button variant="outline" onClick={resetFilters}>
                <X aria-hidden="true" />
                Réinitialiser les filtres
              </Button>
            </div>
          ) : (
            <>
              <EmptyState
                title="Aucun événement pour le moment"
                description={isAdmin ? "Commencez par créer un lieu, puis ajoutez votre premier événement." : "Revenez bientôt !"}
              />
              {isAdmin && (
                <div className="flex flex-wrap justify-center gap-2">
                  <ButtonLink href="/admin/lieux" variant="outline">
                    1. Créer un lieu
                  </ButtonLink>
                  <ButtonLink href="/admin/evenements">2. Créer un événement</ButtonLink>
                </div>
              )}
            </>
          )}
        </div>
      ) : (
        <div className="grid gap-6">
          <ul
            key={`${search}|${date}|${lieuId}|${view.page}`}
            className={cn(
              "grid gap-6 transition-opacity duration-300 sm:grid-cols-2 lg:grid-cols-3",
              view.refreshing && "opacity-60",
            )}
          >
            {view.items.map((ev, index) => (
              <li
                key={ev.id}
                className="animate-fade-up"
                style={{ "--delay": `${Math.min(index, 8) * 70}ms` } as React.CSSProperties}
              >
                <EvenementCard evenement={ev} />
              </li>
            ))}
          </ul>
          <Pagination
            page={view.page}
            totalPages={view.totalPages}
            totalCount={view.totalCount}
            onPageChange={view.setPage}
            label="événement(s)"
          />
        </div>
      )}
    </div>
  )
}

const monthFmt = new Intl.DateTimeFormat("fr-FR", { month: "short" })
const timeFmt = new Intl.DateTimeFormat("fr-FR", { hour: "2-digit", minute: "2-digit" })

function EvenementCard({ evenement }: { evenement: Evenement }) {
  const category = getEventCategory(evenement)
  const CategoryIcon = category.icon
  const debut = new Date(evenement.dateDebut)
  const validDate = !Number.isNaN(debut.getTime())

  return (
    <Card className="group h-full gap-0 py-0 transition-all duration-300 hover:-translate-y-1.5 hover:shadow-xl motion-reduce:hover:translate-y-0">
      <Link href={`/evenements/${evenement.id}`} className="relative block" tabIndex={-1} aria-hidden="true">
        <EventImage category={category} title={evenement.titre} />
        <span className="absolute top-3 left-3 flex items-center gap-1.5 rounded-full bg-white/95 px-2.5 py-1 text-xs font-semibold text-slate-800 shadow-sm backdrop-blur">
          <CategoryIcon className={`size-3.5 ${category.accent}`} aria-hidden="true" />
          {category.label}
        </span>
      </Link>

      <div className="flex flex-1 gap-4 p-4">
        {validDate && (
          <div className="flex w-12 shrink-0 flex-col items-center pt-0.5 text-center leading-none">
            <span className="text-[11px] font-bold tracking-wider text-primary uppercase">
              {monthFmt.format(debut).replace(".", "")}
            </span>
            <span className="mt-1 text-2xl font-bold">{debut.getDate()}</span>
          </div>
        )}
        <div className="min-w-0 flex-1 space-y-2">
          <h3 className="line-clamp-2 text-base leading-snug font-semibold text-pretty">
            <Link href={`/evenements/${evenement.id}`} className="transition-colors hover:text-primary">
              {evenement.titre}
            </Link>
          </h3>
          <div className="grid gap-1 text-sm text-muted-foreground">
            {validDate && (
              <p className="flex items-center gap-2">
                <Clock className="size-3.5 shrink-0 text-primary" aria-hidden="true" />
                {timeFmt.format(debut)}
              </p>
            )}
            <p className="flex items-center gap-2">
              <MapPin className="size-3.5 shrink-0 text-primary" aria-hidden="true" />
              <span className="truncate">
                {evenement.lieuNom}, {evenement.ville}
              </span>
            </p>
          </div>
        </div>
      </div>

      <CardFooter className="border-t-0 bg-transparent px-4 pt-0 pb-4">
        <ButtonLink
          href={`/evenements/${evenement.id}`}
          className="group/btn w-full transition-all duration-300 hover:shadow-md hover:shadow-primary/30"
        >
          Voir les billets
          <ArrowRight
            className="transition-transform duration-300 group-hover/btn:translate-x-1 motion-reduce:transition-none"
            aria-hidden="true"
          />
        </ButtonLink>
      </CardFooter>
    </Card>
  )
}