import { IconButton, Typography } from "@mui/material";
import ArrowLeft from "@mui/icons-material/ArrowLeft";
import ArrowRight from "@mui/icons-material/ArrowRight";

// Botones para pasar de página en las listas del panel
export default function Paginacion({ pagina, total, onCambiar }) {
  if (total <= 1) return null;
  return (
    <div className="mt-3 flex items-center justify-end gap-2">
      <IconButton aria-label="Página anterior" onClick={() => onCambiar(pagina - 1)} disabled={pagina <= 1} color="primary"><ArrowLeft /></IconButton>
      <Typography variant="body2">Página {pagina} de {total}</Typography>
      <IconButton aria-label="Página siguiente" onClick={() => onCambiar(pagina + 1)} disabled={pagina >= total} color="primary"><ArrowRight /></IconButton>
    </div>
  );
}
