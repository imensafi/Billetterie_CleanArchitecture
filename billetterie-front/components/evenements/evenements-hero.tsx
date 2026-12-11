"use client"

import { CalendarDays, MapPin, Mic, Music, Plus, Search, Settings2, Sparkles, Ticket, Trophy, Undo2, X, Zap } from "lucide-react"
import { Button } from "@/components/ui/button"
import { ButtonLink } from "@/components/button-link"
import type { Lieu } from "@/lib/types"

function delay(ms: number) {
  return { "--delay": `${ms}ms` } as React.CSSProperties
}

/** Bandeau principal : dégradé animé, formes lumineuses, texte qui apparaît, illustration de billets. */
export function EvenementsHero({ isAdmin, totalCount }: { isAdmin: boolean; totalCount?: number }) {
  return (
    <section className="animate-fade-up relative isolate overflow-hidden rounded-3xl bg-primary pb-16 text-primary-foreground shadow-xl">
      {/* Décor : formes lumineuses animées et motif de points */}
      <div className="pointer-events-none absolute inset-0 -z-10" aria-hidden="true">
        <div className="animate-gradient absolute inset-0 bg-gradient-to-br from-violet-800 via-primary to-fuchsia-600" />
        <div className="animate-blob absolute -top-24 -left-20 size-80 rounded-full bg-fuchsia-400/40 blur-3xl" />
        <div
          className="animate-blob absolute top-6 -right-16 size-96 rounded-full bg-indigo-400/40 blur-3xl"
          style={delay(-5000)}
        />
        <div
          className="animate-blob absolute -bottom-32 left-1/3 size-80 rounded-full bg-pink-400/30 blur-3xl"
          style={delay(-9000)}
        />
        <div
          className="absolute inset-0 opacity-30"
          style={{
            backgroundImage: "radial-gradient(rgba(255,255,255,0.7) 1.2px, transparent 1.2px)",
            backgroundSize: "26px 26px",
            maskImage: "linear-gradient(to bottom, black, transparent 85%)",
            WebkitMaskImage: "linear-gradient(to bottom, black, transparent 85%)",
          }}
        />
      </div>

      <div className="grid items-center gap-10 px-6 pt-12 pb-4 sm:px-10 lg:grid-cols-[1.15fr_0.85fr] lg:pt-16">
        <div>
          <span
            className="animate-fade-up inline-flex items-center gap-2 rounded-full bg-white/15 px-3 py-1 text-xs font-medium ring-1 ring-white/30 backdrop-blur"
            style={delay(100)}
          >
            <Sparkles className="size-3.5" aria-hidden="true" />
            Billetterie en ligne
            {typeof totalCount === "number" && totalCount > 0 && <span className="opacity-80">· {totalCount} événement(s)</span>}
          </span>

          <h1
            className="animate-fade-up mt-5 text-4xl leading-[1.1] font-extrabold tracking-tight text-balance sm:text-5xl"
            style={delay(200)}
          >
            Vivez des moments{" "}
            <span className="bg-gradient-to-r from-amber-200 via-white to-pink-200 bg-clip-text text-transparent">
              inoubliables
            </span>
          </h1>

          <p className="animate-fade-up mt-4 max-w-xl text-base text-primary-foreground/85 sm:text-lg" style={delay(320)}>
            Concerts, festivals, conférences et spectacles : trouvez votre prochain événement et réservez vos billets en quelques clics.
          </p>

          <ul className="animate-fade-up mt-6 flex flex-wrap gap-x-5 gap-y-2 text-sm text-primary-foreground/90" style={delay(440)}>
            <li className="flex items-center gap-2">
              <Zap className="size-4 text-amber-200" aria-hidden="true" />
              Réservation instantanée
            </li>
            <li className="flex items-center gap-2">
              <Ticket className="size-4 text-amber-200" aria-hidden="true" />
              Billets dans votre compte
            </li>
            <li className="flex items-center gap-2">
              <Undo2 className="size-4 text-amber-200" aria-hidden="true" />
              Annulation simple
            </li>
          </ul>

          {isAdmin && (
            <div className="animate-fade-up mt-6 flex flex-wrap gap-2" style={delay(540)}>
              <ButtonLink href="/admin/lieux" variant="secondary">
                <Settings2 aria-hidden="true" />
                Gérer les lieux
              </ButtonLink>
              <ButtonLink href="/admin/evenements" variant="secondary">
                <Plus aria-hidden="true" />
                Ajouter un événement
              </ButtonLink>
            </div>
          )}
        </div>

        <HeroIllustration />
      </div>
    </section>
  )
}

/** Petite illustration : billets flottants et icônes de catégories. */
function HeroIllustration() {
  const floating = (r: string, d: number) => ({ "--r": r, "--delay": `${d}ms` }) as React.CSSProperties

  return (
    <div className="animate-fade-up relative mx-auto hidden h-72 w-full max-w-sm lg:block" style={delay(400)} aria-hidden="true">
      {/* Billet arrière */}
      <div
        className="animate-float absolute inset-x-10 top-14 h-44 rounded-3xl bg-white/20 ring-1 ring-white/30 backdrop-blur"
        style={floating("6deg", -2000)}
      />
      {/* Billet principal */}
      <div
        className="animate-float absolute inset-x-2 top-6 flex h-48 overflow-hidden rounded-3xl bg-white text-slate-900 shadow-2xl"
        style={floating("-5deg", 0)}
      >
        <div className="flex w-24 shrink-0 flex-col items-center justify-center gap-2 bg-gradient-to-b from-primary to-fuchsia-500 text-white">
          <Music className="size-7" />
          <span className="text-[10px] font-bold tracking-[0.25em]">BILLET</span>
        </div>
        <div className="flex flex-1 flex-col justify-between border-l-2 border-dashed border-slate-200 p-4">
          <div className="space-y-2">
            <div className="h-3 w-3/4 rounded-full bg-slate-800" />
            <div className="h-2.5 w-1/2 rounded-full bg-slate-300" />
            <div className="h-2.5 w-2/3 rounded-full bg-slate-200" />
          </div>
          <div
            className="h-9 rounded-sm opacity-80"
            style={{
              backgroundImage: "repeating-linear-gradient(90deg, #1e1b4b 0 2px, transparent 2px 5px, #1e1b4b 5px 6px, transparent 6px 10px)",
            }}
          />
        </div>
      </div>
      {/* Icônes flottantes */}
      <span
        className="animate-float absolute top-0 -right-2 flex size-12 items-center justify-center rounded-2xl bg-white/20 ring-1 ring-white/40 backdrop-blur"
        style={floating("8deg", -1000)}
      >
        <Mic className="size-5" />
      </span>
      <span
        className="animate-float absolute -bottom-2 left-4 flex size-12 items-center justify-center rounded-2xl bg-white/20 ring-1 ring-white/40 backdrop-blur"
        style={floating("-8deg", -3000)}
      >
        <Trophy className="size-5" />
      </span>
      <span
        className="animate-float absolute right-6 -bottom-4 flex size-11 items-center justify-center rounded-2xl bg-white/20 ring-1 ring-white/40 backdrop-blur"
        style={floating("5deg", -4000)}
      >
        <CalendarDays className="size-5" />
      </span>
    </div>
  )
}

interface SearchPanelProps {
  q: string
  date: string
  lieuId: string
  lieux?: Lieu[]
  onQChange: (value: string) => void
  onDateChange: (value: string) => void
  onLieuChange: (value: string) => void
  onReset: () => void
}

function Field({
  icon: Icon,
  label,
  htmlFor,
  children,
}: {
  icon: React.ElementType
  label: string
  htmlFor: string
  children: React.ReactNode
}) {
  return (
    <div className="group/field relative flex flex-col gap-0.5 border-b px-5 py-3 transition-colors duration-300 focus-within:bg-primary/5 hover:bg-muted/40 md:border-r md:border-b-0">
      <label htmlFor={htmlFor} className="text-[11px] font-semibold tracking-wider text-muted-foreground uppercase">
        {label}
      </label>
      <div className="flex items-center gap-2.5">
        <Icon
          className="size-4 shrink-0 text-primary transition-transform duration-300 group-focus-within/field:scale-110"
          aria-hidden="true"
        />
        {children}
      </div>
      <span className="absolute inset-x-5 bottom-0 h-0.5 origin-left scale-x-0 rounded-full bg-primary transition-transform duration-300 group-focus-within/field:scale-x-100" />
    </div>
  )
}

const fieldInputClass = "w-full min-w-0 bg-transparent text-sm font-medium outline-none placeholder:font-normal placeholder:text-muted-foreground"

/** Zone de recherche et de filtres, placée à cheval sur le bandeau. */
export function EvenementsSearchPanel({
  q,
  date,
  lieuId,
  lieux,
  onQChange,
  onDateChange,
  onLieuChange,
  onReset,
}: SearchPanelProps) {
  const hasFilters = !!q || !!date || !!lieuId

  return (
    <form
      role="search"
      onSubmit={(e) => e.preventDefault()}
      className="animate-fade-up relative z-10 -mt-9 mx-3 grid overflow-hidden rounded-2xl border bg-card shadow-xl ring-1 ring-black/5 sm:mx-8 md:grid-cols-[1.5fr_1fr_1fr_auto]"
      style={delay(600)}
    >
      <Field icon={Search} label="Rechercher" htmlFor="filtre-q">
        <input
          id="filtre-q"
          type="search"
          value={q}
          onChange={(e) => onQChange(e.target.value)}
          placeholder="Nom de l'événement"
          autoComplete="off"
          className={fieldInputClass}
        />
      </Field>

      <Field icon={MapPin} label="Lieu" htmlFor="filtre-lieu">
        <select id="filtre-lieu" value={lieuId} onChange={(e) => onLieuChange(e.target.value)} className={`${fieldInputClass} cursor-pointer`}>
          <option value="">Tous les lieux</option>
          {lieux?.map((l) => (
            <option key={l.id} value={l.id}>
              {l.nom} – {l.ville}
            </option>
          ))}
        </select>
      </Field>

      <Field icon={CalendarDays} label="Date" htmlFor="filtre-date">
        <input
          id="filtre-date"
          type="date"
          value={date}
          onChange={(e) => onDateChange(e.target.value)}
          className={`${fieldInputClass} cursor-pointer`}
        />
      </Field>

      <div className="flex items-center p-3 md:px-4">
        <Button
          type="button"
          variant="outline"
          className="w-full transition-all duration-300 md:w-auto"
          disabled={!hasFilters}
          onClick={onReset}
        >
          <X aria-hidden="true" />
          Réinitialiser
        </Button>
      </div>
    </form>
  )
}