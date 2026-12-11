"use client"

import { useState } from "react"
import useSWR from "swr"
import { api, buildQuery } from "./api"
import type { Evenement, Lieu, PagedResult } from "./types"

export const PAGE_SIZE = 10

async function fetchAllPages<T>(path: string): Promise<T[]> {
  const first = await api<PagedResult<T>>(`${path}${buildQuery({ page: 1, pageSize: 50 })}`)
  const rest = await Promise.all(
    Array.from({ length: Math.max(first.totalPages - 1, 0) }, (_, i) =>
      api<PagedResult<T>>(`${path}${buildQuery({ page: i + 2, pageSize: 50 })}`),
    ),
  )
  return [first, ...rest].flatMap((p) => p.items)
}

export function useAllLieux() {
  return useSWR<Lieu[]>("all:/api/lieux", () => fetchAllPages<Lieu>("/api/lieux"))
}

export function useAllEvenements() {
  return useSWR<Evenement[]>("all:/api/evenements", () =>
    fetchAllPages<Evenement>("/api/evenements"),
  )
}

export function usePaged<T>(path: string | null, params: Record<string, string | number | undefined> = {}) {
  const [page, setPage] = useState(1)
  const key = path ? `${path}${buildQuery({ ...params, page, pageSize: PAGE_SIZE })}` : null
  const swr = useSWR<PagedResult<T>>(key)
  const data = swr.data

  // Step back a page when the last item of a page was removed
  if (data && data.items.length === 0 && page > 1 && data.totalPages < page && !swr.isValidating) {
    setPage(Math.max(data.totalPages, 1))
  }

  return { ...swr, page, setPage }
}
