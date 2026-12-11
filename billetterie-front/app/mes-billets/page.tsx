import { Suspense } from "react"
import { MesBillets } from "@/components/achats/mes-billets"
import { RequireRole } from "@/components/require-role"

export default function MesBilletsPage() {
  return (
    <Suspense fallback={<div className="p-6" aria-busy="true">Chargement...</div>}>
      <RequireRole role="Spectateur">
        <MesBillets />
      </RequireRole>
    </Suspense>
  )
}
