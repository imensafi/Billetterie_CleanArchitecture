"use client"

import Link from "next/link"
import { useState } from "react"
import { Eye, EyeOff, Lock, Music, Ticket, Undo2, Zap } from "lucide-react"
import { Input } from "@/components/ui/input"
import { cn } from "@/lib/utils"

function delay(ms: number) {
  return { "--delay": `${ms}ms` } as React.CSSProperties
}

const perks = [
  { icon: Zap, label: "Réservation instantanée" },
  { icon: Ticket, label: "Tous vos billets dans votre compte" },
  { icon: Undo2, label: "Annulation simple avant l'événement" },
]

interface AuthShellProps {
  /** Texte d'accroche affiché dans le panneau coloré */
  panelTitle: string
  panelText: string
  /** Titre et sous-titre du formulaire */
  title: string
  subtitle: string
  children: React.ReactNode
}

/** Page d'authentification en deux parties : panneau visuel à gauche, formulaire à droite. */
export function AuthShell({ panelTitle, panelText, title, subtitle, children }: AuthShellProps) {
  return (
    <div className="animate-fade-up mx-auto grid w-full max-w-5xl overflow-hidden rounded-3xl border bg-card shadow-xl lg:grid-cols-[0.95fr_1.05fr]">
      {/* Panneau visuel (ordinateur) */}
      <aside className="relative isolate hidden overflow-hidden bg-primary p-10 text-primary-foreground lg:flex lg:flex-col lg:justify-between">
        <div className="pointer-events-none absolute inset-0 -z-10" aria-hidden="true">
          <div className="animate-gradient absolute inset-0 bg-gradient-to-br from-violet-800 via-primary to-fuchsia-600" />
          <div className="animate-blob absolute -top-20 -left-16 size-72 rounded-full bg-fuchsia-400/40 blur-3xl" />
          <div className="animate-blob absolute -right-16 bottom-10 size-80 rounded-full bg-indigo-400/40 blur-3xl" style={delay(-6000)} />
          <div
            className="absolute inset-0 opacity-30"
            style={{
              backgroundImage: "radial-gradient(rgba(255,255,255,0.7) 1.2px, transparent 1.2px)",
              backgroundSize: "26px 26px",
              maskImage: "linear-gradient(to bottom, black, transparent 90%)",
              WebkitMaskImage: "linear-gradient(to bottom, black, transparent 90%)",
            }}
          />
        </div>

        <Link href="/evenements" className="flex w-fit items-center gap-2.5">
          <span className="flex size-9 items-center justify-center rounded-xl bg-white/20 ring-1 ring-white/40 backdrop-blur">
            <Ticket className="size-4.5" aria-hidden="true" />
          </span>
          <span className="text-lg font-bold tracking-tight">Billetterie</span>
        </Link>

        <div className="grid gap-8">
          <div className="animate-fade-up grid gap-3" style={delay(150)}>
            <h2 className="text-3xl leading-tight font-extrabold tracking-tight text-balance">{panelTitle}</h2>
            <p className="max-w-sm text-primary-foreground/85">{panelText}</p>
          </div>

          {/* Petit billet flottant */}
          <div className="relative h-28" aria-hidden="true">
            <div
              className="animate-float absolute top-0 left-0 flex w-64 overflow-hidden rounded-2xl bg-white text-slate-900 shadow-2xl"
              style={{ "--r": "-4deg", "--delay": "0ms" } as React.CSSProperties}
            >
              <div className="flex w-16 shrink-0 items-center justify-center bg-gradient-to-b from-primary to-fuchsia-500 text-white">
                <Music className="size-6" />
              </div>
              <div className="flex-1 space-y-2 border-l-2 border-dashed border-slate-200 p-3">
                <div className="h-2.5 w-3/4 rounded-full bg-slate-800" />
                <div className="h-2 w-1/2 rounded-full bg-slate-300" />
                <div
                  className="h-5 rounded-sm opacity-80"
                  style={{
                    backgroundImage:
                      "repeating-linear-gradient(90deg, #1e1b4b 0 2px, transparent 2px 5px, #1e1b4b 5px 6px, transparent 6px 10px)",
                  }}
                />
              </div>
            </div>
            <div
              className="animate-float absolute top-8 left-24 h-20 w-48 rounded-2xl bg-white/20 ring-1 ring-white/30 backdrop-blur"
              style={{ "--r": "5deg", "--delay": "-2500ms" } as React.CSSProperties}
            />
          </div>

          <ul className="grid gap-3 text-sm">
            {perks.map((perk, i) => (
              <li key={perk.label} className="animate-fade-up flex items-center gap-3" style={delay(300 + i * 120)}>
                <span className="flex size-8 items-center justify-center rounded-lg bg-white/15 ring-1 ring-white/25">
                  <perk.icon className="size-4 text-amber-200" aria-hidden="true" />
                </span>
                {perk.label}
              </li>
            ))}
          </ul>
        </div>
      </aside>

      {/* Formulaire */}
      <section className="flex flex-col justify-center p-6 sm:p-10">
        <div className="mx-auto w-full max-w-md">
          <div className="mb-6 flex items-center gap-3 lg:hidden">
            <span className="flex size-10 items-center justify-center rounded-xl bg-gradient-to-br from-primary to-fuchsia-500 text-primary-foreground shadow-sm">
              <Ticket className="size-5" aria-hidden="true" />
            </span>
            <span className="text-lg font-bold tracking-tight">Billetterie</span>
          </div>
          <h1 className="text-2xl font-bold tracking-tight">{title}</h1>
          <p className="mt-1 mb-6 text-sm text-muted-foreground">{subtitle}</p>
          {children}
        </div>
      </section>
    </div>
  )
}

/** Champ de saisie avec une icône à gauche qui prend la couleur principale quand le champ est actif. */
export function IconInput({
  icon: Icon,
  className,
  ...props
}: React.ComponentProps<typeof Input> & { icon: React.ElementType }) {
  return (
    <div className="relative">
      <Input className={cn("peer h-10 pl-9", className)} {...props} />
      <Icon
        className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground transition-colors duration-200 peer-focus:text-primary"
        aria-hidden="true"
      />
    </div>
  )
}

/** Champ mot de passe avec bouton pour afficher ou masquer la saisie. */
export function PasswordInput({ className, ...props }: Omit<React.ComponentProps<typeof Input>, "type">) {
  const [visible, setVisible] = useState(false)
  return (
    <div className="relative">
      <IconInput icon={Lock} type={visible ? "text" : "password"} className={cn("pr-10", className)} {...props} />
      <button
        type="button"
        onClick={() => setVisible((v) => !v)}
        aria-label={visible ? "Masquer le mot de passe" : "Afficher le mot de passe"}
        className="absolute top-1/2 right-2 flex size-7 -translate-y-1/2 items-center justify-center rounded-md text-muted-foreground transition-colors hover:bg-muted hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
      >
        {visible ? <EyeOff className="size-4" aria-hidden="true" /> : <Eye className="size-4" aria-hidden="true" />}
      </button>
    </div>
  )
}