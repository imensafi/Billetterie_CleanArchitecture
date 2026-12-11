import { MesBillets } from "@/components/achats/mes-billets"
import { RequireRole } from "@/components/require-role"

export default function MesBilletsPage() {
  return (
    <RequireRole role="Spectateur">
      <MesBillets />
    </RequireRole>
  )
}
