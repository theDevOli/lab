export interface IChemicalGet {
  chemicalId: number;
  chemicalName: string;
  concentration: string;
  quantity: number;
  unit: string;
  isPoliceControlled: boolean;
  isArmyControlled: boolean;
  entryDate: string;
  expireDate: string;
  hazards: number[];
}
