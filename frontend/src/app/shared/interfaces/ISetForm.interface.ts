export interface ISetForm {
  method: 'PUT' | 'POST';
  data: any;
  toUpdateData: any;
  // Parte da janela que deve receber o foco ao abrir.
  section?: string;
}
