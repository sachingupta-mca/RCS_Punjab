import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { map } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CreatePaymentRequest,
  CreatePaymentResponse,
  PaymentGatewayName,
  VerifyPaymentResponse,
} from '../models/payment-gateway.models';

@Injectable({ providedIn: 'root' })
export class PaymentGatewayService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.paymentGatewayApiBaseUrl.replace(
    /\/$/,
    '',
  );

  createPayment(payload: CreatePaymentRequest) {
    return this.http
      .post(
        this.buildUrl('/Payments/CreatePayment'),
        payload,
        this.textResponseOptions,
      )
      .pipe(map((raw) => this.parseResponse<CreatePaymentResponse>(raw)));
  }

  verifyPayment(gateway: PaymentGatewayName, payload: unknown) {
    return this.http
      .post(
        this.buildUrl(`/Payments/verify/${gateway}`),
        payload,
        this.textResponseOptions,
      )
      .pipe(map((raw) => this.parseResponse<VerifyPaymentResponse>(raw)));
  }

  private buildUrl(path: string): string {
    const normalized = path.startsWith('/') ? path : `/${path}`;
    return `${this.apiBase}${normalized}`;
  }

  private get textResponseOptions() {
    return {
      responseType: 'text' as const,
    };
  }

  private parseResponse<T>(raw: string): T {
    try {
      return JSON.parse(raw) as T;
    } catch (error) {
      console.error('Payment gateway response not JSON', raw);
      throw new Error('PAYMENT_GATEWAY_INVALID_RESPONSE');
    }
  }
}
