export interface ILegend {
  unit: string;
  description: string;
}

export interface IAnalysisParameter {
  parameterId: number | null;
  parameterName: string;
  inputQuantity: number;
  unit: string | null;
  officialDoc: string | null;
  vmp: string | null;
  equation: string | null;
}

export interface IAnalysisTypeSave {
  labelName: string;
  reportType: string;
  sampleType: string;
  price: number;
  legends: ILegend[];
  parameters: IAnalysisParameter[];
}

export interface IAnalysisTypeGet extends IAnalysisTypeSave {
  catalogId: number;
  layoutFile: string;
  hasOwnLayout: boolean;
}
