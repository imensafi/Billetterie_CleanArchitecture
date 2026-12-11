"use client"

import { ChevronLeft, ChevronRight } from "lucide-react"
import { Button } from "@/components/ui/button"

interface PaginationProps {
  page: number
  totalPages: number
  totalCount: number
  onPageChange: (page: number) => void
  label?: string
}

export function Pagination({
  page,
  totalPages,
  totalCount,
  onPageChange,
  label = "élément(s)",
}: PaginationProps) {
  const pages = Math.max(totalPages, 1)
  return (
    <nav
      aria-label="Pagination"
      className="flex flex-col items-center justify-between gap-3 border-t pt-4 text-sm sm:flex-row"
    >
      <p className="text-muted-foreground">
        {totalCount} {label} au total
      </p>
      <div className="flex items-center gap-2">
        <Button
          variant="outline"
          size="sm"
          onClick={() => onPageChange(page - 1)}
          disabled={page <= 1}
        >
          <ChevronLeft aria-hidden="true" />
          Précédent
        </Button>
        <span className="min-w-24 text-center font-medium" aria-live="polite">
          Page {Math.min(page, pages)} sur {pages}
        </span>
        <Button
          variant="outline"
          size="sm"
          onClick={() => onPageChange(page + 1)}
          disabled={page >= pages}
        >
          Suivant
          <ChevronRight aria-hidden="true" />
        </Button>
      </div>
    </nav>
  )
}
