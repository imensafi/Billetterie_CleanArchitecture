"use client"

import { createContext, useCallback, useContext, useEffect, useMemo, useState } from "react"
import { useRouter } from "next/navigation"
import { toast } from "sonner"
import { useSWRConfig } from "swr"
import { AUTH_STORAGE_KEY, readStoredAuth, setUnauthorizedHandler } from "./api"
import type { AuthResponse } from "./types"

interface AuthContextValue {
  user: AuthResponse | null
  ready: boolean
  isAdmin: boolean
  isSpectateur: boolean
  hasRole: (role: string) => boolean
  login: (auth: AuthResponse) => void
  logout: () => void
}

const AuthContext = createContext<AuthContextValue | null>(null)

function isExpired(auth: AuthResponse) {
  const exp = new Date(auth.expiresAt).getTime()
  return !Number.isNaN(exp) && exp < Date.now()
}

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const router = useRouter()
  const { mutate } = useSWRConfig()
  const [user, setUser] = useState<AuthResponse | null>(null)
  const [ready, setReady] = useState(false)

  // Doit être déclaré AVANT les effets qui l'utilisent
  const clearCache = useCallback(() => {
    mutate(() => true, undefined, { revalidate: false })
  }, [mutate])

  // Lecture de la session au chargement
  useEffect(() => {
    const stored = readStoredAuth()
    if (stored && isExpired(stored)) {
      window.localStorage.removeItem(AUTH_STORAGE_KEY)
    } else {
      setUser(stored)
    }
    setReady(true)
  }, [])

  // Synchronise la session quand un autre onglet se connecte ou se déconnecte
  useEffect(() => {
    function onStorage(e: StorageEvent) {
      if (e.key !== null && e.key !== AUTH_STORAGE_KEY) return
      const stored = readStoredAuth()
      setUser(stored && !isExpired(stored) ? stored : null)
      clearCache()
    }
    window.addEventListener("storage", onStorage)
    return () => window.removeEventListener("storage", onStorage)
  }, [clearCache])

  const login = useCallback(
    (auth: AuthResponse) => {
      window.localStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify(auth))
      clearCache()
      setUser(auth)
    },
    [clearCache],
  )

  const logout = useCallback(() => {
    window.localStorage.removeItem(AUTH_STORAGE_KEY)
    clearCache()
    setUser(null)
  }, [clearCache])

  useEffect(() => {
    setUnauthorizedHandler(() => {
      logout()
      toast.error("Votre session a expiré. Veuillez vous reconnecter.")
      router.replace("/login")
    })
    return () => setUnauthorizedHandler(null)
  }, [logout, router])

  const value = useMemo<AuthContextValue>(() => {
    const roles = user?.roles ?? []
    return {
      user,
      ready,
      isAdmin: roles.includes("Admin"),
      isSpectateur: roles.includes("Spectateur"),
      hasRole: (role: string) => roles.includes(role),
      login,
      logout,
    }
  }, [user, ready, login, logout])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error("useAuth doit être utilisé dans un AuthProvider")
  return ctx
}