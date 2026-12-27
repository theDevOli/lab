import { IAnalysisTypeGet } from '../api-contracts/IAnalysisType.interface';

export interface IAnalysisTypeDetails {
  labelName: string;
  reportType: string;
  sampleType: string;
  price: string;
  parameterCount: number;
  layout: string;
  details: IAnalysisTypeGet;
}
