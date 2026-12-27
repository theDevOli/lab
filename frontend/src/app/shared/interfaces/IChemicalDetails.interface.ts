import { IChemicalGet } from '../api-contracts/IChemicalGet.interface';

export interface IChemicalDetails {
  chemicalName: string;
  concentration: string;
  stock: string;
  control: string | null;
  hazardClasses: string | null;
  expireDate: string;
  expireStatus: string;
  details: IChemicalGet;
}
