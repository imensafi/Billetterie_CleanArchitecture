import { API_URL, api } from "./api"

/** Transforme le chemin d'une photo renvoyé par l'API (ex. /uploads/abc.jpg) en adresse complète. */
export function resolveImageUrl(url?: string | null): string | undefined {
  if (!url) return undefined
  if (/^https?:\/\//i.test(url)) return url
  return `${API_URL}${url.startsWith("/") ? url : `/${url}`}`
}

/** Envoie une photo à l'API (administrateur) et retourne son chemin. */
export async function uploadImage(file: File): Promise<string> {
  const form = new FormData()
  form.append("file", file)
  const result = await api<{ url: string }>("/api/uploads/images", { method: "POST", body: form })
  return result.url
}