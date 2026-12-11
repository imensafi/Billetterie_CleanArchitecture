import { Drama, Mic, Music, Palette, PartyPopper, Ticket, Trophy, type LucideIcon } from "lucide-react"
import { resolveImageUrl } from "./upload"

export type EventCategoryKey = "concert" | "festival" | "conference" | "spectacle" | "sport" | "culture" | "evenement"

export interface EventCategory {
  key: EventCategoryKey
  label: string
  icon: LucideIcon
  /** Dégradé de l'illustration par défaut */
  gradient: string
  /** Couleur de l'icône dans le badge */
  accent: string
  /** Mots-clés (sans accents, en minuscules) cherchés dans le titre et la description */
  keywords: string[]
  /** Photo de l'événement (photo de son artiste), renseignée par getEventCategory */
  photo?: string
}

export const EVENT_CATEGORIES: EventCategory[] = [
  {
    key: "festival",
    label: "Festival",
    icon: PartyPopper,
    gradient: "from-orange-500 via-pink-500 to-fuchsia-600",
    accent: "text-pink-600",
    keywords: ["festival", "carnaval", "fete"],
  },
  {
    key: "concert",
    label: "Concert",
    icon: Music,
    gradient: "from-violet-600 via-fuchsia-600 to-pink-500",
    accent: "text-fuchsia-600",
    keywords: ["concert", "musique", "music", "malouf", "jazz", "rap", "orchestre", "chanson", "recital", "dj", "live", "chanteur", "chanteuse"],
  },
  {
    key: "conference",
    label: "Conférence",
    icon: Mic,
    gradient: "from-indigo-700 via-blue-600 to-cyan-500",
    accent: "text-blue-600",
    keywords: ["conference", "congres", "forum", "seminaire", "atelier", "workshop", "summit", "tech", "formation", "colloque", "days"],
  },
  {
    key: "spectacle",
    label: "Spectacle",
    icon: Drama,
    gradient: "from-purple-800 via-fuchsia-700 to-rose-500",
    accent: "text-purple-600",
    keywords: ["theatre", "piece", "spectacle", "comedie", "humour", "one man", "danse", "cirque", "opera", "magie", "marionnette"],
  },
  {
    key: "sport",
    label: "Sport",
    icon: Trophy,
    gradient: "from-emerald-600 via-teal-600 to-cyan-600",
    accent: "text-emerald-600",
    keywords: ["match", "handball", "football", "foot", "basket", "volley", "tournoi", "course", "marathon", "sport", "tennis", "rugby"],
  },
  {
    key: "culture",
    label: "Culture",
    icon: Palette,
    gradient: "from-amber-500 via-orange-500 to-rose-500",
    accent: "text-orange-600",
    keywords: ["exposition", "expo", "musee", "cinema", "film", "art", "culture", "litterature", "salon", "galerie"],
  },
]

export const DEFAULT_CATEGORY: EventCategory = {
  key: "evenement",
  label: "Événement",
  icon: Ticket,
  gradient: "from-primary via-violet-600 to-fuchsia-500",
  accent: "text-primary",
  keywords: [],
}

/**
 * Photos facultatives par catégorie.
 * Dépose une image dans le dossier public/images/events/ puis indique son chemin ici, par exemple :
 *   concert: "/images/events/concert.jpg",
 * Sans photo (ou si le fichier est introuvable), l'illustration colorée par défaut est affichée.
 */
export const CATEGORY_PHOTOS: Partial<Record<EventCategoryKey, string>> = {}

function normalize(text: string) {
  return text
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .toLowerCase()
}

/**
 * Déduit la catégorie d'un événement à partir de son titre puis de sa description.
 * Si l'événement a un artiste avec photo (imageUrl), cette photo est jointe au résultat (champ photo).
 */
export function getEventCategory(evenement: {
  titre: string
  description?: string | null
  imageUrl?: string | null
}): EventCategory {
  const photo = resolveImageUrl(evenement.imageUrl)
  const detected = detectCategory(evenement)
  // Un artiste avec photo = événement musical : on évite la catégorie générique « Événement »
  const concert = EVENT_CATEGORIES.find((c) => c.key === "concert")
  const category = photo && detected.key === "evenement" && concert ? concert : detected
  return { ...category, photo }
}

function detectCategory(evenement: { titre: string; description?: string | null }): EventCategory {
  const sources = [normalize(evenement.titre ?? ""), normalize(evenement.description ?? "")]
  for (const text of sources) {
    const words = text.split(/[^a-z0-9]+/)
    for (const category of EVENT_CATEGORIES) {
      if (category.keywords.some((k) => (k.includes(" ") ? text.includes(k) : words.includes(k)))) {
        return category
      }
    }
  }
  return DEFAULT_CATEGORY
}