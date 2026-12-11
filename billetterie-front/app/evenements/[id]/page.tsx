import { EvenementDetail } from "@/components/evenements/evenement-detail"

export default async function EvenementPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params
  return <EvenementDetail id={id} />
}
