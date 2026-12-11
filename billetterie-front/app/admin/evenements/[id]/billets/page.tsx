import { BilletsAdmin } from "@/components/admin/billets-admin"

export default async function AdminBilletsPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params
  return <BilletsAdmin evenementId={id} />
}
