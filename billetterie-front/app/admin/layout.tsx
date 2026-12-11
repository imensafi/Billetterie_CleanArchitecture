import { Suspense } from "react"
import { RequireRole } from "@/components/require-role"

export default function AdminLayout({ children }: { children: React.ReactNode }) {
  return (
    <Suspense fallback={<div className="p-6" aria-busy="true">Chargement...</div>}>
      <RequireRole role="Admin">{children}</RequireRole>
    </Suspense>
  )
}
