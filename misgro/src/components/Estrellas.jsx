import StarIcon from "@mui/icons-material/Star";
import StarBorderIcon from "@mui/icons-material/StarBorder";

// Muestra de 1 a 5 estrellas. Con onElegir, se pueden presionar para calificar
export default function Estrellas({ valor, onElegir, tamano = "small" }) {
  const numeros = [1, 2, 3, 4, 5];
  const icono = (n) =>
    n <= Math.round(valor) ? <StarIcon fontSize={tamano} /> : <StarBorderIcon fontSize={tamano} />;

  if (!onElegir) {
    return (
      <span className="inline-flex text-[#c77700]" role="img" aria-label={`${Number(valor).toFixed(1)} de 5 estrellas`}>
        {numeros.map((n) => <span key={n} aria-hidden="true">{icono(n)}</span>)}
      </span>
    );
  }

  return (
    <span className="inline-flex text-[#c77700]" role="radiogroup" aria-label="Calificación">
      {numeros.map((n) => (
        <button
          key={n}
          type="button"
          role="radio"
          aria-checked={valor === n}
          aria-label={`${n} ${n === 1 ? "estrella" : "estrellas"}`}
          onClick={() => onElegir(n)}
          className="cursor-pointer p-1"
        >
          {icono(n)}
        </button>
      ))}
    </span>
  );
}
