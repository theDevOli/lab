export interface INpkFormulation {
  formulation: string | null;
  quantityInHa: number | null;
  quantityInTarefa: number | null;
}

// Insumos informados para uma cultura. O que fica nulo é calculado pela API.
export interface IRecommendation {
  cropId: number;
  base: INpkFormulation | null;
  cover: INpkFormulation | null;
}
