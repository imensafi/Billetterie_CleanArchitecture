export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export interface AuthResponse {
  token: string
  expiresAt: string
  email: string
  nomComplet: string
  roles: string[]
}

export interface RegisterRequest {
  nom: string
  prenom: string
  email: string
  telephone?: string
  password: string
}

export interface LoginRequest {
  email: string
  password: string
}

export interface Lieu {
  id: number
  nom: string
  adresse: string
  ville: string
  capacite: number
}

export type LieuInput = Omit<Lieu, "id">

export interface Artiste {
  id: number
  nom: string
  /** Chemin de la photo sur l'API (ex. /uploads/abc.jpg) */
  imageUrl?: string | null
}

export interface ArtisteInput {
  nom: string
  imageUrl?: string | null
}

export interface Evenement {
  id: number
  titre: string
  description: string
  dateDebut: string
  dateFin: string
  lieuId: number
  lieuNom: string
  ville: string
  artisteId?: number | null
  artisteNom?: string | null
  /** Photo de l'artiste de l'événement */
  imageUrl?: string | null
}

export interface EvenementInput {
  titre: string
  description: string
  dateDebut: string
  dateFin: string
  lieuId: number
  artisteId?: number | null
}

export interface TypeBillet {
  id: number
  libelle: string
  tarif: number
  quantiteTotale: number
  quantiteRestante: number
  evenementId: number
}

export interface TypeBilletCreateInput {
  libelle: string
  tarif: number
  quantiteTotale: number
  evenementId: number
}

export type TypeBilletUpdateInput = Omit<TypeBilletCreateInput, "evenementId">

export interface EvenementDetail extends Evenement {
  typesBillets: TypeBillet[]
}

export type StatutAchat = "Confirme" | "Annule"

export interface Achat {
  id: number
  dateAchat: string
  quantite: number
  montantTotal: number
  statut: StatutAchat
  typeBilletId: number
  typeBilletLibelle: string
  evenementId: number
  evenementTitre: string
  imageUrl?: string | null
}

export interface AchatInput {
  typeBilletId: number
  quantite: number
}

export interface Role {
  name: string
}

export interface RoleAssignment {
  email: string
  role: string
}

export interface Utilisateur {
  id: string
  email: string
  nom: string
  prenom: string
  roles: string[]
}

export interface Statistiques {
  evenementId: number
  titre: string
  recettes: number
  billetsVendus: number
  quantiteTotale: number
  tauxRemplissage: number
  imageUrl?: string | null
}