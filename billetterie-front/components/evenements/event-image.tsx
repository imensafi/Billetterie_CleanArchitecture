"use client"

import { useState } from "react"
import { cn } from "@/lib/utils"
import { CATEGORY_PHOTOS, type EventCategory } from "@/lib/event-category"

/**
 * Image d'un événement : photo de la catégorie si elle est configurée, sinon illustration colorée.
 * Le zoom au survol s'active quand le parent possède la classe "group".
 */
export function EventImage({
  category,
  title,
  className,
}: {
  category: EventCategory
  title: string
  className?: string
}) {
  // Photo de l'artiste si elle existe, sinon photo de la catégorie, sinon illustration colorée
  const photo = category.photo ?? CATEGORY_PHOTOS[category.key]
  const [failedPhoto, setFailedPhoto] = useState<string | null>(null)
  const failed = failedPhoto === photo
  const Icon = category.icon

  return (
    <div className={cn("relative aspect-[16/10] w-full overflow-hidden bg-muted", className)}>
      <div className="absolute inset-0 transition-transform duration-700 ease-out group-hover:scale-110 motion-reduce:transform-none motion-reduce:transition-none">
        {photo && !failed ? (
          // eslint-disable-next-line @next/next/no-img-element
          <img
            src={photo}
            alt={title}
            loading="lazy"
            onError={() => setFailedPhoto(photo ?? null)}
            className="size-full object-cover object-[center_25%]"
          />
        ) : (
          <div className={cn("absolute inset-0 bg-gradient-to-br", category.gradient)} aria-hidden="true">
            <div
              className="absolute inset-0 opacity-40"
              style={{
                backgroundImage: "radial-gradient(rgba(255,255,255,0.55) 1.5px, transparent 1.5px)",
                backgroundSize: "20px 20px",
              }}
            />
            <div className="absolute -top-12 -right-10 size-48 rounded-full bg-white/20 blur-2xl" />
            <div className="absolute -bottom-14 -left-10 size-56 rounded-full bg-black/20 blur-2xl" />
            <Icon className="absolute -right-2 -bottom-4 size-28 -rotate-12 text-white/20" strokeWidth={1.25} />
            <div className="absolute inset-0 flex items-center justify-center">
              <span className="flex size-16 items-center justify-center rounded-2xl bg-white/20 shadow-lg ring-1 ring-white/40 backdrop-blur-sm">
                <Icon className="size-8 text-white" strokeWidth={1.75} />
              </span>
            </div>
          </div>
        )}
      </div>
      <div
        className="pointer-events-none absolute inset-0 bg-gradient-to-t from-black/35 via-transparent to-transparent"
        aria-hidden="true"
      />
    </div>
  )
}