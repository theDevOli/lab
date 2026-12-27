import { IRecommendation } from '../interfaces/IRecommendation.interface';

// A lista traz só o que a tabela mostra; o que é opcional vem ao abrir o protocolo.
export interface IDisplayProtocolGet {
  protocolId: string;
  cashFlowId: number;
  entryDate: string;
  reportDate: string;
  isCollectedByClient?: boolean;
  catalogId: number;
  reportType?: string;
  price: number;
  clientName: string;
  clientTaxId: string;
  area: string;
  ccir?: string;
  itrNirf?: string;
  propertyName: string;
  city: string;
  postalCode?: string;
  stateId?: number;
  stateCode: string;
  totalPaid: number | null;
  partnerId?: string | null;
  partnerName: string | null;
  paymentDate?: string;
  reportId: string;
  hasResults: boolean;
  results?: object[] | null;
  crops?: number[];
  recommendations?: IRecommendation[] | null;
  clientId?: number;
  propertyId?: number;
  transactionId?: number;
}
