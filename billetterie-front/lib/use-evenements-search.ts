"use client"

import { useEffect, useState } from "react"
import useSWR from "swr"
import { api, buildQuery } from "./api"
import type { Evenement, PagedResult } from "./types"

/** Retarde la mise à jour d'une valeur (évite un calcul à chaque frappe). */
export function useDebouncedValue<T>(value: T, delay = 250) {
  const [debounced, setDebounced] = useState(value)
  useEffect(() => {
    const timer = setTimeout(() => setDebounced(value), delay)
    return () => clearTimeout(timer)
  }, [value, delay])
  return debounced
}

function normalizeText(text: string) {
  return text
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .toLowerCase()
}

/** Tous les mots tapés doivent se retrouver dans le titre (sans tenir compte des accents ni des majuscules). */
export function matchesTitle(titre: string, query: string) {
  const words = normalizeText(query).split(/\s+/).filter(Boolean)
  const title = normalizeText(titre)
  return words.every((word) => title.includes(word))
}

interface SearchParams {
  date?: string
  lieuId?: string
}

// L'API n'a pas de filtre par nom : on charge les événements (par pages de 50) puis on filtre côté navigateur.
async function fetchAllEvenements({ date, lieuId }: SearchParams): Promise<Evenement[]> {
  const base = { date: date || undefined, lieuId: lieuId || undefined }
  const first = await api<PagedResult<Evenement>>(`/api/evenements${buildQuery({ ...base, page: 1, pageSize: 50 })}`)
  const totalPages = Math.min(first.totalPages, 10)
  const rest = await Promise.all(
    Array.from({ length: Math.max(totalPages - 1, 0) }, (_, i) =>
      api<PagedResult<Evenement>>(`/api/evenements${buildQuery({ ...base, page: i + 2, pageSize: 50 })}`),
    ),
  )
  return [first, ...rest].flatMap((p) => p.items)
}

export function useEvenementsRecherche(enabled: boolean, params: SearchParams) {
  return useSWR<Evenement[]>(
    enabled ? ["evenements-recherche", params.date ?? "", params.lieuId ?? ""] : null,
    () => fetchAllEvenements(params),
  )
}