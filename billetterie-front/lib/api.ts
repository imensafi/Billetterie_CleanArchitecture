import type { AuthResponse } from "./types"

export const API_URL = (
  process.env.NEXT_PUBLIC_API_URL || "http://localhost:5194"
).replace(/\/+$/, "")

export const AUTH_STORAGE_KEY = "billetterie.auth"

export type FieldErrors = Record<string, string[]>

export class ApiError extends Error {
  status: number
  fieldErrors: FieldErrors

  constructor(message: string, status: number, fieldErrors: FieldErrors = {}) {
    super(message)
    this.name = "ApiError"
    this.status = status
    this.fieldErrors = fieldErrors
  }
}

let unauthorizedHandler: (() => void) | null = null

export function setUnauthorizedHandler(handler: (() => void) | null) {
  unauthorizedHandler = handler
}

export function readStoredAuth(): AuthResponse | null {
  if (typeof window === "undefined") return null
  try {
    const raw = window.localStorage.getItem(AUTH_STORAGE_KEY)
    return raw ? (JSON.parse(raw) as AuthResponse) : null
  } catch {
    return null
  }
}

const DEFAULT_MESSAGES: Record<number, string> = {
  400: "Requête invalide.",
  401: "Vous devez être connecté.",
  403: "Accès refusé.",
  404: "Ressource introuvable.",
  409: "Conflit : l'opération est impossible.",
  500: "Erreur interne du serveur.",
}

function normalizeFieldErrors(errors: unknown): FieldErrors {
  if (!errors || typeof errors !== "object") return {}
  const result: FieldErrors = {}
  for (const [key, value] of Object.entries(errors as Record<string, unknown>)) {
    const messages = Array.isArray(value) ? value.map(String) : [String(value)]
    const cleanKey = key.replace(/^\$\./, "").split(".").pop() ?? key
    const normalized = cleanKey.charAt(0).toLowerCase() + cleanKey.slice(1)
    result[normalized] = [...(result[normalized] ?? []), ...messages]
  }
  return result
}

async function buildError(res: Response): Promise<ApiError> {
  let body: unknown = null
  const text = await res.text().catch(() => "")
  if (text) {
    try {
      body = JSON.parse(text)
    } catch {
      body = text
    }
  }

  let message = DEFAULT_MESSAGES[res.status] ?? `Erreur ${res.status}.`
  let fieldErrors: FieldErrors = {}

  if (typeof body === "string" && body.trim()) {
    message = body.trim()
  } else if (body && typeof body === "object") {
    const b = body as {
      detail?: string
      title?: string
      message?: string
      errors?: unknown
    }
    fieldErrors = normalizeFieldErrors(b.errors)
    const allFieldMessages = Object.values(fieldErrors).flat()
    if (b.detail) message = b.detail
    else if (allFieldMessages.length > 0) message = allFieldMessages.join(" ")
    else if (b.message) message = b.message
    else if (b.title) message = b.title
  }

  return new ApiError(message, res.status, fieldErrors)
}

type ApiOptions = Omit<RequestInit, "body"> & { body?: unknown }

export async function api<T = unknown>(
  path: string,
  { body, headers, ...init }: ApiOptions = {},
): Promise<T> {
  const token = readStoredAuth()?.token
      const finalHeaders = new Headers(headers)
  // Un fichier est envoyé en FormData : le navigateur fixe lui-même le Content-Type
  const isForm = typeof FormData !== "undefined" && body instanceof FormData
  finalHeaders.set("Accept", "application/json")
  if (body !== undefined && !isForm) finalHeaders.set("Content-Type", "application/json")
  if (token) finalHeaders.set("Authorization", `Bearer ${token}`)

  let res: Response
  try {
    res = await fetch(`${API_URL}${path.startsWith("/") ? path : `/${path}`}`, {
      ...init,
      headers: finalHeaders,
          body: body !== undefined ? (isForm ? (body as FormData) : JSON.stringify(body)) : undefined,
    })
  } catch {
    throw new ApiError(
      `Impossible de joindre le serveur (${API_URL}). Vérifiez que l'API est démarrée.`,
      0,
    )
  }

  if (!res.ok) {
    const error = await buildError(res)
    if (res.status === 401 && token && unauthorizedHandler) {
      unauthorizedHandler()
    }
    throw error
  }

  if (res.status === 204) return undefined as T
  const text = await res.text()
  return (text ? JSON.parse(text) : undefined) as T
}

export const fetcher = <T>(path: string) => api<T>(path)

export function buildQuery(params: Record<string, string | number | undefined | null>) {
  const search = new URLSearchParams()
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && value !== "") {
      search.set(key, String(value))
    }
  }
  const qs = search.toString()
  return qs ? `?${qs}` : ""
}

export function getErrorMessage(error: unknown): string {
  if (error instanceof Error) return error.message
  return "Une erreur inattendue est survenue."
}
