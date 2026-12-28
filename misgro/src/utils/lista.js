import { useState } from "react";

// Busca y divide en páginas una lista ya cargada. La usan las tablas del panel
export function useListaFiltrada(lista, porPagina = 5) {
  const [busqueda, setBusqueda] = useState("");
  const [pagina, setPagina] = useState(1);

  const texto = busqueda.trim().toLowerCase();
  const filtrados = lista.filter((x) => `${x.id} ${x.name}`.toLowerCase().includes(texto));
  const total = Math.max(1, Math.ceil(filtrados.length / porPagina));
  // Si se borró el último de una página, vuelve a la anterior
  const actual = Math.min(pagina, total);

  return {
    visibles: filtrados.slice((actual - 1) * porPagina, actual * porPagina),
    pagina: actual,
    total,
    setPagina,
    busqueda,
    buscar: (valor) => {
      setBusqueda(valor);
      setPagina(1);
    },
  };
}
