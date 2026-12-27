import { IChemicalGet } from './IChemicalGet.interface';

export interface IChemicalUpsert extends Omit<IChemicalGet, 'chemicalId'> {
  // Só vai no pedido de edição.
  chemicalId?: number;
}
