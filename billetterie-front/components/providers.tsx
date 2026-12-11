"use client"

import { useEffect } from "react"
import { SWRConfig } from "swr"
import { Toaster } from "@/components/ui/sonner"
import { fetcher } from "@/lib/api"
import { AuthProvider } from "@/lib/auth-context"

// Les extensions de navigateur (ex. MetaMask) peuvent lever des erreurs qui n'ont aucun lien avec l'application.
function isBrowserExtensionError(reason: unknown) {
  const text = `${(reason as Error)?.message ?? ""} ${(reason as Error)?.stack ?? ""} ${String(reason)}`
  return text.includes("chrome-extension://") || text.includes("MetaMask")
}

export function Providers({ children }: { children: React.ReactNode }) {
  useEffect(() => {
    const onRejection = (event: PromiseRejectionEvent) => {
      if (isBrowserExtensionError(event.reason)) {
        event.preventDefault()
        event.stopImmediatePropagation()
      }
    }
    window.addEventListener("unhandledrejection", onRejection, true)
    return () => window.removeEventListener("unhandledrejection", onRejection, true)
  }, [])

  return (
    <SWRConfig
      value={{
        fetcher,
        revalidateOnFocus: false,
        shouldRetryOnError: false,
        keepPreviousData: true,
      }}
    >
      <AuthProvider>
        {children}
        <Toaster richColors position="top-right" />
      </AuthProvider>
    </SWRConfig>
  )
}