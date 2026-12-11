"use client"

import { useEffect, useRef, useState } from "react"
import { useSWRConfig } from "swr"
import { toast } from "sonner"
import { ImagePlus, Mic, Plus } from "lucide-react"
import { Button } from "@/components/ui/button"
import { Card, CardContent } from "@/components/ui/card"
import { Dialog, DialogContent, DialogFooter } from "@/components/ui/dialog"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { DialogHeading, RowActions, SubmitButton, rowStyle } from "@/components/admin/admin-ui"
import { ConfirmDialog } from "@/components/confirm-dialog"
import { FormField, useFormErrors } from "@/components/form-field"
import { Pagination } from "@/components/pagination"
import { EmptyState, ErrorState, PageHeader, TableSkeleton } from "@/components/states"
import { api, getErrorMessage } from "@/lib/api"
import { usePaged } from "@/lib/hooks"
import { resolveImageUrl, uploadImage } from "@/lib/upload"
import { cn } from "@/lib/utils"
import type { Artiste, ArtisteInput } from "@/lib/types"

const MAX_PHOTO_BYTES = 3 * 1024 * 1024
const ACCEPTED_TYPES = ["image/jpeg", "image/png", "image/webp"]

function initialsOf(name: string) {
  const parts = name.trim().split(/\s+/).filter(Boolean)
  return (parts[0]?.[0] ?? "?").concat(parts[1]?.[0] ?? "").toUpperCase()
}

/** Photo ronde de l'artiste, ou ses initiales si aucune photo n'est disponible. */
function ArtistAvatar({ name, src, className }: { name: string; src?: string; className?: string }) {
  const [failedSrc, setFailedSrc] = useState<string | null>(null)

  if (src && failedSrc !== src) {
    return (
      // eslint-disable-next-line @next/next/no-img-element
      <img
        src={src}
        alt={name}
        onError={() => setFailedSrc(src)}
        className={cn("size-12 shrink-0 rounded-full object-cover object-[center_25%] ring-2 ring-card", className)}
      />
    )
  }

  return (
    <span
      className={cn(
        "flex size-12 shrink-0 items-center justify-center rounded-full bg-gradient-to-br from-primary to-fuchsia-500 text-sm font-bold text-primary-foreground",
        className,
      )}
      aria-hidden="true"
    >
      {name.trim() ? initialsOf(name) : <Mic className="size-5" />}
    </span>
  )
}

export function ArtistesAdmin() {
  const { mutate: globalMutate } = useSWRConfig()
  const { data, error, isLoading, mutate, page, setPage } = usePaged<Artiste>("/api/artistes")
  const [editing, setEditing] = useState<Artiste | "new" | null>(null)
  const [toDelete, setToDelete] = useState<Artiste | null>(null)

  async function refresh() {
    await Promise.all([mutate(), globalMutate("all:/api/artistes")])
  }

  async function supprimer() {
    if (!toDelete) return
    try {
      await api(`/api/artistes/${toDelete.id}`, { method: "DELETE" })
      toast.success("Artiste supprimé.")
      await refresh()
    } catch (error) {
      toast.error(getErrorMessage(error))
      throw error
    }
  }

  return (
    <div>
      <PageHeader
        title="Artistes"
        description="Gérez les chanteurs et leurs photos : elles illustrent les événements auxquels vous les associez."
        action={
          <Button onClick={() => setEditing("new")}>
            <Plus aria-hidden="true" />
            Nouvel artiste
          </Button>
        }
      />
      <Card className="animate-fade-up">
        <CardContent>
          {error ? (
            <ErrorState message={getErrorMessage(error)} />
          ) : isLoading || !data ? (
            <TableSkeleton />
          ) : data.items.length === 0 ? (
            <div className="grid gap-4">
              <EmptyState
                title="Aucun artiste"
                description="Ajoutez un artiste avec sa photo, puis choisissez-le dans le formulaire d'un événement."
              />
              <div className="flex justify-center">
                <Button onClick={() => setEditing("new")}>
                  <Plus aria-hidden="true" />
                  Ajouter un artiste
                </Button>
              </div>
            </div>
          ) : (
            <div className="grid gap-4">
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>Artiste</TableHead>
                    <TableHead>Photo</TableHead>
                    <TableHead className="text-right">Actions</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {data.items.map((a, index) => (
                    <TableRow key={a.id} className="animate-fade-up" style={rowStyle(index)}>
                      <TableCell>
                        <div className="flex items-center gap-3">
                          <ArtistAvatar name={a.nom} src={resolveImageUrl(a.imageUrl)} />
                          <span className="font-semibold">{a.nom}</span>
                        </div>
                      </TableCell>
                      <TableCell>
                        {a.imageUrl ? (
                          <span className="rounded-full bg-emerald-100 px-3 py-1 text-xs font-semibold text-emerald-700">
                            Photo ajoutée
                          </span>
                        ) : (
                          <span className="rounded-full bg-muted px-3 py-1 text-xs font-medium text-muted-foreground">
                            Sans photo
                          </span>
                        )}
                      </TableCell>
                      <TableCell>
                        <RowActions name={a.nom} onEdit={() => setEditing(a)} onDelete={() => setToDelete(a)} />
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
              <Pagination
                page={page}
                totalPages={data.totalPages}
                totalCount={data.totalCount}
                onPageChange={setPage}
                label="artiste(s)"
              />
            </div>
          )}
        </CardContent>
      </Card>

      <ArtisteDialog
        key={editing === "new" ? "new" : (editing?.id ?? "closed")}
        artiste={editing}
        onClose={() => setEditing(null)}
        onSaved={refresh}
      />

      <ConfirmDialog
        open={!!toDelete}
        onOpenChange={(o) => !o && setToDelete(null)}
        title="Supprimer cet artiste ?"
        description={`L'artiste « ${toDelete?.nom ?? ""} » et sa photo seront supprimés. Ce n'est possible que s'il n'est lié à aucun événement.`}
        confirmLabel="Supprimer"
        onConfirm={supprimer}
      />
    </div>
  )
}

function ArtisteDialog({
  artiste,
  onClose,
  onSaved,
}: {
  artiste: Artiste | "new" | null
  onClose: () => void
  onSaved: () => Promise<unknown>
}) {
  const isEdit = artiste !== null && artiste !== "new"
  const [nom, setNom] = useState(isEdit ? artiste.nom : "")
  const [file, setFile] = useState<File | null>(null)
  const [previewUrl, setPreviewUrl] = useState<string | null>(null)
  const [removed, setRemoved] = useState(false)
  const [loading, setLoading] = useState(false)
  const fileInput = useRef<HTMLInputElement>(null)
  const { errors, setErrors, handleError, reset } = useFormErrors()

  // Aperçu de la photo choisie (libéré quand elle change ou quand la fenêtre se ferme)
  useEffect(() => {
    if (!file) {
      setPreviewUrl(null)
      return
    }
    const url = URL.createObjectURL(file)
    setPreviewUrl(url)
    return () => URL.revokeObjectURL(url)
  }, [file])

  const existingUrl = isEdit && !removed ? resolveImageUrl(artiste.imageUrl) : undefined
  const shownPhoto = previewUrl ?? existingUrl

  function handleFileChange(e: React.ChangeEvent<HTMLInputElement>) {
    const selected = e.target.files?.[0]
    e.target.value = ""
    if (!selected) return
    if (!ACCEPTED_TYPES.includes(selected.type)) {
      setErrors({ file: ["Formats acceptés : JPG, PNG ou WEBP."] })
      return
    }
    if (selected.size > MAX_PHOTO_BYTES) {
      setErrors({ file: ["La photo ne doit pas dépasser 3 Mo."] })
      return
    }
    reset()
    setFile(selected)
    setRemoved(false)
  }

  function removePhoto() {
    setFile(null)
    setRemoved(true)
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault()
    reset()
    setLoading(true)
    try {
      // La photo n'est envoyée qu'à l'enregistrement : annuler la fenêtre ne laisse aucun fichier inutile
      let imageUrl: string | null = removed ? null : isEdit ? (artiste.imageUrl ?? null) : null
      if (file) imageUrl = await uploadImage(file)

      const body: ArtisteInput = { nom: nom.trim(), imageUrl }
      if (isEdit) {
        await api(`/api/artistes/${artiste.id}`, { method: "PUT", body })
        toast.success("Artiste modifié.")
      } else {
        await api("/api/artistes", { method: "POST", body })
        toast.success("Artiste créé.")
      }
      await onSaved()
      onClose()
    } catch (error) {
      handleError(error)
    } finally {
      setLoading(false)
    }
  }

  return (
    <Dialog open={artiste !== null} onOpenChange={(o) => !o && onClose()}>
      <DialogContent>
        <DialogHeading
          icon={Mic}
          title={isEdit ? "Modifier l'artiste" : "Nouvel artiste"}
          description="Son nom et sa photo apparaîtront sur les événements associés."
        />
        <form onSubmit={handleSubmit} className="grid gap-4" noValidate>
          <FormField id="artiste-nom" label="Nom de l'artiste" error={errors.nom}>
            <Input id="artiste-nom" value={nom} onChange={(e) => setNom(e.target.value)} placeholder="Ex. : Haifa Wahbi" />
          </FormField>

          <div className="grid gap-2">
            <Label htmlFor="artiste-photo">Photo</Label>
            <div className="flex items-center gap-4 rounded-xl border border-dashed border-primary/30 bg-primary/5 p-4">
              <ArtistAvatar name={nom} src={shownPhoto} className="size-20 text-lg" />
              <div className="grid gap-2">
                <input
                  ref={fileInput}
                  id="artiste-photo"
                  type="file"
                  accept={ACCEPTED_TYPES.join(",")}
                  className="sr-only"
                  onChange={handleFileChange}
                />
                <div className="flex flex-wrap gap-2">
                  <Button type="button" variant="outline" size="sm" onClick={() => fileInput.current?.click()}>
                    <ImagePlus aria-hidden="true" />
                    {shownPhoto ? "Changer la photo" : "Choisir une photo"}
                  </Button>
                  {shownPhoto && (
                    <Button type="button" variant="ghost" size="sm" onClick={removePhoto}>
                      Retirer
                    </Button>
                  )}
                </div>
                <p className="text-xs text-muted-foreground">JPG, PNG ou WEBP · 3 Mo maximum</p>
              </div>
            </div>
            {(errors.file || errors.imageUrl) && (
              <p role="alert" className="text-sm text-destructive">
                {[...(errors.file ?? []), ...(errors.imageUrl ?? [])].join(" ")}
              </p>
            )}
          </div>

          <DialogFooter>
            <Button type="button" variant="outline" onClick={onClose} disabled={loading}>
              Annuler
            </Button>
            <SubmitButton loading={loading} />
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}