export type SignType = 'None' | 'A3Full' | 'A4FullLandscape' | 'A4QuarterLandscape' | 'A4QuarterPortrait' | 'A416SplitPortrait' | 'A432SplitPortrait';
export type VerificationStatus = 'Correct' | 'WrongPrice' | 'WrongPromotionDate' | 'MissingSign' | 'DamagedSign';
export type TaskStatus = 'Open' | 'Done';

export interface ImportStatus { importedAt: string | null; rowsProcessed: number; }
export interface InfoStatus {
  locationImport: ImportStatus | null;
  priceImport: ImportStatus | null;
  stockImport: ImportStatus | null;
  productCount: number;
  signCount: number;
  openReprintCount: number;
  openRepairCount: number;
}

export interface VerifyItem {
  signId: string;
  sku: string;
  primaryBarcode: string | null;
  productName: string;
  productModel: string | null;
  brand: string | null;
  location: string;
  currentPrice: number | null;
  promotionStartDate: string | null;
  promotionEndDate: string | null;
  signType: SignType;
  signQuantity: number;
  needsVerification: boolean;
}

export interface ReprintRequest {
  id: string;
  sku: string;
  location: string;
  primaryBarcode: string | null;
  productName: string;
  signType: SignType;
  quantity: number;
  reason: string;
  status: TaskStatus;
  createdAt: string;
}

export interface RepairRequest {
  id: string;
  sku: string;
  location: string;
  signType: SignType;
  notes: string;
  photoFileName: string | null;
  status: TaskStatus;
  createdAt: string;
}
