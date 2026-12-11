"use client"

import useSWR from "swr"
import { api, buildQuery } from "./api"
import type { Artiste, PagedResult } from "./types"

async function fetchAllArtistes(): Promise<Artiste[]> {
  const first = await api<PagedResult<Artiste>>(`/api/artistes${buildQuery({ page: 1, pageSize: 50 })}`)
  const totalPages = Math.min(first.totalPages, 20)
  const rest = await Promise.all(
    Array.from({ length: Math.max(totalPages - 1, 0) }, (_, i) =>
      api<PagedResult<Artiste>>(`/api/artistes${buildQuery({ page: i + 2, pageSize: 50 })}`),
    ),
  )
  return [first, ...rest].flatMap((p) => p.items)
}

/** Tous les artistes (pour les listes déroulantes). */
export function useAllArtistes() {
  return useSWR<Artiste[]>("all:/api/artistes", fetchAllArtistes)
}