/** @type {import('next').NextConfig} */
const nextConfig = {
  // Supprime la pastille "N / Issue" affichée en bas à gauche en mode développement
  devIndicators: false,
  typescript: {
    ignoreBuildErrors: true,
  },
  images: {
    unoptimized: true,
  },
}

export default nextConfig