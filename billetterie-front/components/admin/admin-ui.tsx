"use client"

import { useState } from "react"
import { Loader2, Pencil, Trash2 } from "lucide-react"
import { Button } from "@/components/ui/button"
import { Card } from "@/components/ui/card"
import { DialogDescription, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { CATEGORY_PHOTOS, type EventCategory } from "@/lib/event-category"
import { cn } from "@/lib/utils"

/** Délai d'apparition d'une ligne de tableau (effet en cascade). */
export function rowStyle(index: number) {
  return { "--delay": `${Math.min(index, 10) * 50}ms` } as React.CSSProperties
}

/** Boutons d'action d'une ligne : modifier et supprimer, avec une teinte au survol. */
export function RowActions({
  name,
  onEdit,
  onDelete,
  children,
}: {
  name: string
  onEdit: () => void
  onDelete: () => void
  children?: React.ReactNode
}) {
  return (
    <div className="flex items-center justify-end gap-1">
      {children}
      <Button
        variant="ghost"
        size="icon-sm"
        onClick={onEdit}
        aria-label={`Modifier ${name}`}
        title="Modifier"
        className="transition-colors hover:bg-primary/10 hover:text-primary"
      >
        <Pencil aria-hidden="true" />
      </Button>
      <Button
        variant="ghost"
        size="icon-sm"
        onClick={onDelete}
        aria-label={`Supprimer ${name}`}
        title="Supprimer"
        className="text-destructive transition-colors hover:bg-destructive/10 hover:text-destructive"
      >
        <Trash2 aria-hidden="true" />
      </Button>
    </div>
  )
}

/** En-tête de boîte de dialogue avec une icône colorée. */
export function DialogHeading({
  icon: Icon,
  title,
  description,
}: {
  icon: React.ElementType
  title: string
  description: string
}) {
  return (
    <DialogHeader>
      <div className="flex items-center gap-3">
        <span className="flex size-10 shrink-0 items-center justify-center rounded-xl bg-gradient-to-br from-primary to-fuchsia-500 text-primary-foreground shadow-sm">
          <Icon className="size-5" aria-hidden="true" />
        </span>
        <div className="grid gap-0.5">
          <DialogTitle>{title}</DialogTitle>
          <DialogDescription>{description}</DialogDescription>
        </div>
      </div>
    </DialogHeader>
  )
}

/** Bouton d'envoi d'un formulaire, avec indicateur de chargement. */
export function SubmitButton({
  loading,
  children = "Enregistrer",
  loadingText = "Enregistrement...",
}: {
  loading: boolean
  children?: React.ReactNode
  loadingText?: string
}) {
  return (
    <Button type="submit" disabled={loading}>
      {loading ? (
        <>
          <Loader2 className="animate-spin" aria-hidden="true" />
          {loadingText}
        </>
      ) : (
        children
      )}
    </Button>
  )
}

/** Carte de chiffre clé. */
export function StatCard({
  icon: Icon,
  label,
  value,
  hint,
  index = 0,
}: {
  icon: React.ElementType
  label: string
  value: React.ReactNode
  hint?: string
  index?: number
}) {
  return (
    <Card
      className="animate-fade-up flex-row items-center gap-4 p-4 transition-shadow hover:shadow-md"
      style={{ "--delay": `${index * 80}ms` } as React.CSSProperties}
    >
      <span className="flex size-11 shrink-0 items-center justify-center rounded-xl bg-primary/10 text-primary">
        <Icon className="size-5" aria-hidden="true" />
      </span>
      <div className="min-w-0">
        <p className="text-xs font-medium text-muted-foreground">{label}</p>
        <p className="text-2xl leading-tight font-bold tracking-tight">{value}</p>
        {hint && <p className="text-xs text-muted-foreground">{hint}</p>}
      </div>
    </Card>
  )
}

/** Petite vignette d'événement : photo de l'artiste ou illustration de la catégorie. */
export function EventThumb({
  category,
  title,
  className,
}: {
  category: EventCategory
  title: string
  className?: string
}) {
  const photo = category.photo ?? CATEGORY_PHOTOS[category.key]
  const [failedPhoto, setFailedPhoto] = useState<string | null>(null)
  const Icon = category.icon

  if (photo && failedPhoto !== photo) {
    return (
      // eslint-disable-next-line @next/next/no-img-element
      <img
        src={photo}
        alt={title}
        loading="lazy"
        onError={() => setFailedPhoto(photo)}
        className={cn("size-14 shrink-0 rounded-lg object-cover object-[center_25%]", className)}
      />
    )
  }

  return (
    <span
      className={cn(
        "flex size-14 shrink-0 items-center justify-center rounded-lg bg-gradient-to-br text-white",
        category.gradient,
        className,
      )}
      aria-hidden="true"
    >
      <Icon className="size-6" strokeWidth={1.75} />
    </span>
  )
}