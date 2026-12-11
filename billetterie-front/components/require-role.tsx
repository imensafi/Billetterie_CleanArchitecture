"use client"

import { useEffect } from "react"
import { usePathname, useRouter, useSearchParams } from "next/navigation"
import { ShieldX } from "lucide-react"
import { ButtonLink } from "@/components/button-link"
import { TableSkeleton } from "@/components/states"
import { useAuth } from "@/lib/auth-context"

interface RequireRoleProps {
  role: string
  children: React.ReactNode
}

export function RequireRole({ role, children }: RequireRoleProps) {
  const { user, ready, hasRole } = useAuth()
  const router = useRouter()
  const pathname = usePathname()
  const searchParams = useSearchParams()

  useEffect(() => {
    if (ready && !user) {
      const redirectUrl = searchParams.get("redirect") || pathname
      router.replace(`/login?redirect=${encodeURIComponent(redirectUrl)}`)
    }
  }, [ready, user, router, pathname, searchParams])

  // Affichage d'un squelette de chargement tant que l'authentification n'est pas prête
  if (!ready || !user) {
    return <TableSkeleton />
  }

  // Vérification du rôle requis
  if (!hasRole(role)) {
    return (
      <div className="mx-auto flex max-w-md flex-col items-center gap-3 py-16 text-center">
        <ShieldX className="size-10 text-destructive" aria-hidden="true" />
        <h1 className="text-2xl font-semibold">Accès refusé</h1>
        <p className="text-sm text-muted-foreground">
          Cette page est réservée au rôle « {role} ».
        </p>
        <ButtonLink href="/evenements">Retour aux événements</ButtonLink>
      </div>
    )
  }

  return <>{children}</>
}