export interface IRectification {
  date: string;
  // Nulo quando a mudança foi feita fora do sistema.
  userName: string | null;
  changes: { field: string; before: string | null; after: string | null }[];
}
