import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface UrbanLocalBodyCategory {
  localbodyTypeCode: number;
  localbodyTypeName: string;
  localbodyTypeNameHindi: string;
  localbodyTypeNameLocalLang: string;
}

export interface UrbanLocalBody {
  localbodyCode: number;
  localBodyName: string;
  localBodyNameHindi: string;
  localBodyNameLocalLang: string;
  localbodyTypeCode: number;
}

export interface UlbWard {
  wardCode: number;
  wardName: string;
  wardNameHindi: string;
  wardNameLocal: string;
  localBodyCode: number;
}

@Injectable({ providedIn: 'root' })
export class UrbanLocalBodyService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.apiBaseUrl.replace(/\/$/, '');

  getCategoriesByState(
    stateCode: number,
  ): Observable<UrbanLocalBodyCategory[]> {
    return this.http.get<UrbanLocalBodyCategory[]>(
      `${this.apiBase}/UrbanLocalBodies/Categories/ByState/${stateCode}`,
    );
  }

  getLocalBodiesByCategory(
    stateCode: number,
    categoryCode: number,
  ): Observable<UrbanLocalBody[]> {
    return this.http.get<UrbanLocalBody[]>(
      `${this.apiBase}/UrbanLocalBodies/ByState/${stateCode}/ByCategory/${categoryCode}`,
    );
  }

  getWardsByLocalBody(localBodyCode: number): Observable<UlbWard[]> {
    return this.http.get<UlbWard[]>(
      `${this.apiBase}/UrbanLocalBodies/Wards/ByLocalBody/${localBodyCode}`,
    );
  }
}
