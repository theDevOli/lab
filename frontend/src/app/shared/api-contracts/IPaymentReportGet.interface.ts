export interface IPaymentTotal {
  label: string;
  paid: number;
  pending: number;
  partnerId: string | null;
}

export interface IPaymentEntry {
  protocolId: string;
  partnerName: string;
  clientName: string;
  entryDate: string;
  price: number;
  paid: number;
  pending: number;
  daysOpen: number;
}

export interface IPaymentReportGet {
  paid: number;
  pending: number;
  oldestDays: number;
  years: number[];
  partners: IPaymentTotal[];
  periods: IPaymentTotal[];
  debts: IPaymentEntry[];
}
