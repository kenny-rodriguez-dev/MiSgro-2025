"use client";

import NextLink from "next/link";
import { Breadcrumbs, Link as MUILink, Typography } from "@mui/material";

// Ruta de la página, por ejemplo Inicio / Productos
export default function Breadcrumb({ items }) {
  return (
    <Breadcrumbs aria-label="Ruta de navegación" sx={{ color: "var(--suave)", mb: 2 }}>
      {items.map((item, idx) => {
        const isLast = idx === items.length - 1;
        if (isLast) {
          // El último no lleva enlace
          return (
            <Typography key={idx} color="var(--texto)" fontWeight="bold">
              {item.label}
            </Typography>
          );
        }
        return (
          <MUILink
            key={idx}
            component={NextLink}
            href={item.href}
            underline="hover"
            color="inherit"
          >
            {item.label}
          </MUILink>
        );
      })}
    </Breadcrumbs>
  );
}
