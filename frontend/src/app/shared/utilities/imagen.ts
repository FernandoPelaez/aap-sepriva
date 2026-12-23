// El servidor admite PNG de hasta 1 MB. Al volver a dibujar se descartan los metadatos.
export async function prepararImagen(archivo: File): Promise<Blob> {
  if (!['image/jpeg', 'image/png'].includes(archivo.type) || archivo.size > 5_242_880) {
    throw new Error('Selecciona un archivo JPG o PNG de hasta 5 MB.');
  }

  const origen = await createImageBitmap(archivo);
  try {
    const escala = Math.min(1, 512 / Math.max(origen.width, origen.height));
    const canvas = document.createElement('canvas');
    canvas.width = Math.max(1, Math.round(origen.width * escala));
    canvas.height = Math.max(1, Math.round(origen.height * escala));
    canvas.getContext('2d')!.drawImage(origen, 0, 0, canvas.width, canvas.height);

    const png = await new Promise<Blob | null>(resolve => canvas.toBlob(resolve, 'image/png'));
    if (!png || png.size > 1_048_576) {
      throw new Error('No fue posible preparar la imagen.');
    }

    return png;
  } finally {
    origen.close();
  }
}
