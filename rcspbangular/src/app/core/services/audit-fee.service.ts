import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AuditFeeTask,
  AuditFeeReceipt,
  AuditFeePaymentCallback,
  InitiateAuditFeePaymentRequest,
} from '../models/audit-module.models';

@Injectable({
  providedIn: 'root',
})
export class AuditFeeService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.rcsapiBaseUrl}/AuditFee`;

  getAuditFeeTask(
    userSocietyId: number,
    auditId: number
  ): Observable<AuditFeeTask> {
    const params = new HttpParams().set(
      'UserSocietyId',
      userSocietyId.toString()
    );
    return this.http.get<AuditFeeTask>(`${this.baseUrl}/task/${auditId}`, {
      params,
    });
  }

  initiatePayment(
    payload: InitiateAuditFeePaymentRequest
  ): Observable<{ paymentId: number }> {
    return this.http.post<{ paymentId: number }>(`${this.baseUrl}/initiate`, {
      userSoceityId: payload.userSocietyId,
      auditId: payload.auditId,
      financialYear: payload.financialYear,
    });
  }

  confirmPayment(
    payload: AuditFeePaymentCallback
  ): Observable<AuditFeeReceipt> {
    return this.http.post<AuditFeeReceipt>(`${this.baseUrl}/confirm`, {
      paymentId: payload.paymentId,
      transactionId: payload.transactionId,
      paymentStatus: payload.paymentStatus,
      paymentReference: payload.paymentReference,
    });
  }
}
