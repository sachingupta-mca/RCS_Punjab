export type PaymentGatewayName = 'Razorpay' | 'SBIEpay';

export interface CreatePaymentRequest {
  orderId: string;
  userId: string;
  amount: number;
  paymentMethod: string;
  gateway: PaymentGatewayName;
}

export interface CreatePaymentResponse {
  gateway: PaymentGatewayName | string;
  transactionId: string;
  key?: string;
}

export interface VerifyPaymentResponse {
  success: boolean;
  message: string;
  verifiedBy?: string;
}
