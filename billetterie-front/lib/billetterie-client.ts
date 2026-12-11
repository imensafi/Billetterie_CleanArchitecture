/**
 * Client de l'API Billetterie.Api
 */
export const API_URL = (process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5194').replace(/\/$/, '')

// ---------- Types (reflètent les DTO de l'API) ----------
export type Paged<T> = { items: T[]; page: number; pageSize: number; totalCount: number; totalPages: number }

export type Lieu = { id: number; nom: string; adresse: string; ville: string; capacite: number }

export type TypeBillet = {
  id: number
  libelle: string
  tarif: number
  quantiteTotale: number
  quantiteRestante: number
  evenementId: number
}

export type Evenement = {
  id: number
  titre: string
  description: string | null
  dateDebut: string
  dateFin: string
  lieuId: number
  lieuNom: string | null
  ville: string | null
  artisteId: number | null
  artisteNom: string | null
  imageUrl: string | null
  prixMin: number | null
  estComplet: boolean
}
export type EvenementDetail = Evenement & { typesBillets: TypeBillet[] }

export type ModePaiement = 'CarteBancaire' | 'PortefeuilleMobile' | 'PointDeVente'

export type Achat = {
  id: number
  dateAchat: string
  quantite: number
  montantTotal: number
  statut: 'Confirme' | 'Annule' | 'Reserve' | 'Utilise'
  modePaiement: ModePaiement
  codeBillet: string | null
  referencePaiement: string | null
  datePaiement: string | null
  reservationExpireLe: string | null
  pointDeVenteId: number | null
  pointDeVenteNom: string | null
  pointDeVenteAdresse: string | null
  typeBilletId: number
  typeBilletLibelle: string
  evenementId: number
  evenementTitre: string
  imageUrl: string | null
}

export type StatistiquesEvenement = {
  evenementId: number
  titre: string
  recettes: number
  billetsVendus: number
  quantiteTotale: number
  tauxRemplissage: number
  imageUrl: string | null
}

export type PointVente = {
  id: number
  nom: string
  adresse: string
  ville: string
  latitude: number
  longitude: number
  telephone: string | null
  horaires: string | null
}
export type PointVenteProche = PointVente & { distanceKm: number }

export type Spectateur = {
  id: number
  nom: string
  prenom: string
  email: string
  telephone: string | null
  domicileAdresse: string | null
  domicileLatitude: number | null
  domicileLongitude: number | null
}

export type ModePaiementInfo = { code: ModePaiement; libelle: string; enLigne: boolean; necessitePointDeVente: boolean }

export type Session = { token: string; expiresAt: string; email: string; nomComplet: string; roles: string[] }



// APRÈS :
const KEY = 'billetterie.auth'

export const session = {
  get(): Session | null {
    try {
      const raw = typeof window === 'undefined' ? null : localStorage.getItem(KEY)
      if (!raw) return null
      const s = JSON.parse(raw) as Session
      // Vérifie si le token n'est pas expiré
      return new Date(s.expiresAt).getTime() > Date.now() ? s : null
    } catch {
      return null
    }
  },
  set: (s: Session) => localStorage.setItem(KEY, JSON.stringify(s)),
  clear: () => localStorage.removeItem(KEY),
  isAdmin: () => !!session.get()?.roles.includes('Admin'),
}

// ---------- Erreurs ----------
export class ApiError extends Error {
  constructor(message: string, public status: number) {
    super(message)
  }
}

// ---------- Appel HTTP ----------
async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers)
  if (init.body && !headers.has('Content-Type')) headers.set('Content-Type', 'application/json')
  
  // Récupération du token
  const token = session.get()?.token
  if (token) {
    headers.set('Authorization', `Bearer ${token}`)
  } else {
    console.warn("⚠️ Aucun token trouvé dans le localStorage. La requête sera anonyme.");
  }

  let res: Response
  try {
    res = await fetch(`${API_URL}${path}`, { ...init, headers })
  } catch {
    throw new ApiError(`Impossible de joindre le serveur (${API_URL}).`, 0)
  }

  if (!res.ok) {
    let message = ''
    try {
      const p = await res.json() // ProblemDetails de .NET
      message = (p?.errors ? (Object.values(p.errors).flat()[0] as string) : undefined) ?? p?.detail ?? p?.title ?? ''
    } catch {}
    
    // Message de secours si l'API ne renvoie pas de texte clair
    if (!message) {
      message = res.status === 401 
        ? 'Non autorisé (401). Vérifiez votre connexion ou vos droits.' 
        : res.status === 403 
          ? 'Accès refusé (403). Les administrateurs ne peuvent pas acheter.' 
          : `Erreur ${res.status}`
    }
    
    throw new ApiError(message, res.status)
  }
  
  return res.status === 204 ? (undefined as T) : ((await res.json()) as T)
}

const qs = (o: Record<string, string | number | undefined | null>) => {
  const sp = new URLSearchParams()
  for (const [k, v] of Object.entries(o)) if (v !== undefined && v !== null && v !== '') sp.set(k, String(v))
  const s = sp.toString()
  return s ? `?${s}` : ''
}

export const imageSrc = (url?: string | null) => (!url ? '' : url.startsWith('http') ? url : `${API_URL}${url}`)

// ---------- Authentification ----------
export async function login(email: string, password: string): Promise<Session> {
  const s = await request<Session>('/api/auth/login', { method: 'POST', body: JSON.stringify({ email, password }) })
  session.set(s)
  return s
}

export async function register(data: { nom: string; prenom: string; email: string; password: string; telephone?: string }) {
  const s = await request<Session>('/api/auth/register', { method: 'POST', body: JSON.stringify(data) })
  session.set(s)
  return s
}

export const logout = () => session.clear()

// ---------- Lieux & événements ----------
export const getLieux = (page = 1, pageSize = 50) => request<Paged<Lieu>>(`/api/lieux${qs({ page, pageSize })}`)

export const getEvenements = (p: { q?: string; date?: string; lieuId?: number | string; page?: number; pageSize?: number } = {}) =>
  request<Paged<Evenement>>(`/api/evenements${qs({ q: p.q, date: p.date, lieuId: p.lieuId, page: p.page ?? 1, pageSize: p.pageSize ?? 8 })}`)

export const getEvenement = (id: number | string) => request<EvenementDetail>(`/api/evenements/${id}`)

// ---------- Achats ----------
export const modesPaiement = () => request<ModePaiementInfo[]>('/api/achats/modes-paiement')

export const acheter = (
  typeBilletId: number | string,
  quantite: number,
  modePaiement: ModePaiement = 'CarteBancaire',
  pointDeVenteId?: number,
) =>
  request<Achat>('/api/achats', {
    method: 'POST',
    body: JSON.stringify({ typeBilletId: Number(typeBilletId), quantite, modePaiement, pointDeVenteId }),
  })

export async function qrCodeUrl(achatId: number | string): Promise<string> {
  const token = session.get()?.token
  const res = await fetch(`${API_URL}/api/achats/${achatId}/qrcode`, { headers: token ? { Authorization: `Bearer ${token}` } : {} })
  if (!res.ok) {
    let message = `Erreur ${res.status}`
    try { message = (await res.json())?.detail ?? message } catch {}
    throw new ApiError(message, res.status)
  }
  return URL.createObjectURL(await res.blob())
}

// ---------- Points de vente ----------
export const pointsVente = (p: { ville?: string; page?: number; pageSize?: number } = {}) =>
  request<Paged<PointVente>>(`/api/points-vente${qs({ ville: p.ville, page: p.page ?? 1, pageSize: p.pageSize ?? 20 })}`)

export const pointsVenteProches = (p: { latitude?: number; longitude?: number; limite?: number; rayonKm?: number } = {}) =>
  request<PointVenteProche[]>(`/api/points-vente/proches${qs({ latitude: p.latitude, longitude: p.longitude, limite: p.limite ?? 5, rayonKm: p.rayonKm })}`)

// ---------- Profil spectateur (domicile) ----------
export const monProfil = () => request<Spectateur>('/api/spectateurs/moi')
export const enregistrerDomicile = (d: { latitude: number; longitude: number; adresse?: string }) =>
  request<Spectateur>('/api/spectateurs/moi/domicile', { method: 'PUT', body: JSON.stringify(d) })

export const mesAchats = (page = 1, pageSize = 20) => request<Paged<Achat>>(`/api/achats/mes-achats${qs({ page, pageSize })}`)

export const annulerAchat = (id: number | string) => request<void>(`/api/achats/${id}`, { method: 'DELETE' })

// ---------- Administration (rôle Admin) ----------
export const tousLesAchats = (page = 1, pageSize = 20) => request<Paged<Achat>>(`/api/achats${qs({ page, pageSize })}`)
export const statistiquesEvenement = (id: number | string) => request<StatistiquesEvenement>(`/api/evenements/${id}/statistiques`)

export const confirmerPaiement = (code: string) =>
  request<Achat>('/api/achats/confirmer-paiement', { method: 'POST', body: JSON.stringify({ code }) })

export const scannerBillet = (code: string) =>
  request<Achat>('/api/achats/scanner', { method: 'POST', body: JSON.stringify({ code }) })