/**
 * Appels API ajoutés pour : mode de paiement, point de vente le plus proche, QR code, contrôle des billets.
 * S'appuie sur ta session existante (readStoredAuth de lib/api.ts) : ne remplace RIEN de ton code actuel.
 */
import { readStoredAuth } from "./api"

const API_URL = (process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5194").replace(/\/$/, "")

export class PaiementApiError extends Error {
  constructor(message: string, public status: number) {
    super(message)
  }
}

async function call<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers)
  if (init.body && !headers.has("Content-Type")) headers.set("Content-Type", "application/json")
  const token = readStoredAuth()?.token
  if (token) headers.set("Authorization", `Bearer ${token}`)

  let res: Response
  try {
    res = await fetch(`${API_URL}${path}`, { ...init, headers })
  } catch {
    throw new PaiementApiError(`Impossible de joindre le serveur (${API_URL}). Vérifiez que l'API est démarrée.`, 0)
  }

  if (!res.ok) {
    let message = ""
    try {
      const p = await res.json() // ProblemDetails
      message = (p?.errors ? (Object.values(p.errors).flat()[0] as string) : undefined) ?? p?.detail ?? p?.title ?? ""
    } catch {}
    throw new PaiementApiError(message || `Erreur ${res.status}`, res.status)
  }
  return res.status === 204 ? (undefined as T) : ((await res.json()) as T)
}

const qs = (o: Record<string, string | number | undefined | null>) => {
  const sp = new URLSearchParams()
  for (const [k, v] of Object.entries(o)) if (v !== undefined && v !== null && v !== "") sp.set(k, String(v))
  const s = sp.toString()
  return s ? `?${s}` : ""
}

// ---------- Types ----------
export type ModePaiement = "CarteBancaire" | "PortefeuilleMobile" | "PointDeVente"
export type ModePaiementInfo = { code: ModePaiement; libelle: string; enLigne: boolean; necessitePointDeVente: boolean }

/** Confirme = payé · Reserve = à payer au point de vente · Utilise = scanné à l'entrée · Annule */
export type StatutAchat = "Confirme" | "Annule" | "Reserve" | "Utilise"

export type AchatPaiement = {
  id: number
  statut: StatutAchat
  modePaiement: ModePaiement
  montantTotal: number
  quantite: number
  codeBillet: string | null
  referencePaiement: string | null
  reservationExpireLe: string | null
  pointDeVenteId: number | null
  pointDeVenteNom: string | null
  pointDeVenteAdresse: string | null
  evenementTitre: string
  typeBilletLibelle: string
}

export type PointVenteProche = {
  id: number
  nom: string
  adresse: string
  ville: string
  latitude: number
  longitude: number
  telephone: string | null
  horaires: string | null
  distanceKm: number
}

// ---------- Paiement et réservation ----------
export const modesPaiement = () => call<ModePaiementInfo[]>("/api/achats/modes-paiement")

/**
 * CarteBancaire / PortefeuilleMobile : paiement en ligne simulé, billet payé tout de suite.
 * PointDeVente : réservation à payer sur place (pointDeVenteId obligatoire).
 * 409 si le stock est épuisé (message dans error.message).
 */
export const acheterAvecPaiement = (
  typeBilletId: number | string,
  quantite: number,
  modePaiement: ModePaiement = "CarteBancaire",
  pointDeVenteId?: number,
) =>
  call<AchatPaiement>("/api/achats", {
    method: "POST",
    body: JSON.stringify({ typeBilletId: Number(typeBilletId), quantite, modePaiement, pointDeVenteId }),
  })

// ---------- Points de vente ----------
/** Du plus proche au plus éloigné. Sans coordonnées : domicile enregistré (400 s'il n'y en a pas). */
export const pointsVenteProches = (p: { latitude?: number; longitude?: number; limite?: number; rayonKm?: number } = {}) =>
  call<PointVenteProche[]>(`/api/points-vente/proches${qs({ latitude: p.latitude, longitude: p.longitude, limite: p.limite ?? 5, rayonKm: p.rayonKm })}`)

export const enregistrerDomicile = (d: { latitude: number; longitude: number; adresse?: string }) =>
  call<unknown>("/api/spectateurs/moi/domicile", { method: "PUT", body: JSON.stringify(d) })

// ---------- QR code ----------
/** Image PNG du QR code (récupérée avec le token). Penser à URL.revokeObjectURL() ensuite. */
export async function qrCodeUrl(achatId: number | string): Promise<string> {
  const token = readStoredAuth()?.token
  const res = await fetch(`${API_URL}/api/achats/${achatId}/qrcode`, {
    headers: token ? { Authorization: `Bearer ${token}` } : {},
  })
  if (!res.ok) {
    let message = `Erreur ${res.status}`
    try { message = (await res.json())?.detail ?? message } catch {}
    throw new PaiementApiError(message, res.status)
  }
  return URL.createObjectURL(await res.blob())
}

// ---------- Contrôle (Admin) ----------
/** Agent du point de vente : encaisse une réservation (Reserve -> Confirme). */
export const confirmerPaiement = (code: string) =>
  call<AchatPaiement>("/api/achats/confirmer-paiement", { method: "POST", body: JSON.stringify({ code }) })

/** Entrée : accepte un billet payé une seule fois (Confirme -> Utilise). */
export const scannerBillet = (code: string) =>
  call<AchatPaiement>("/api/achats/scanner", { method: "POST", body: JSON.stringify({ code }) })
