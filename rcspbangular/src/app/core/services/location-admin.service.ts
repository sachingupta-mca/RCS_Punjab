import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  CircleOption,
  CirclePayload,
  DistrictOption,
  DistrictPayload,
  LocationHierarchy,
  TehsilOption,
  TehsilPayload,
} from '../models/location.models';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class LocationAdminService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.apiBaseUrl.replace(/\/$/, '');

  getHierarchy(): Observable<LocationHierarchy> {
    return this.http.get<LocationHierarchy>(
      `${this.apiBase}/locations/hierarchy/PB`
    );
  }

  createDistrict(
    stateId: number,
    payload: DistrictPayload
  ): Observable<DistrictOption> {
    return this.http.post<DistrictOption>(
      `${this.apiBase}/locations/states/${stateId}/districts`,
      payload
    );
  }

  updateDistrict(
    districtId: string,
    payload: DistrictPayload
  ): Observable<DistrictOption> {
    return this.http.put<DistrictOption>(
      `${this.apiBase}/locations/districts/${districtId}`,
      payload
    );
  }

  deleteDistrict(districtId: string): Observable<void> {
    return this.http.delete<void>(
      `${this.apiBase}/locations/districts/${districtId}`
    );
  }

  createTehsil(
    districtId: string,
    payload: TehsilPayload
  ): Observable<TehsilOption> {
    return this.http.post<TehsilOption>(
      `${this.apiBase}/locations/districts/${districtId}/tehsils`,
      payload
    );
  }

  updateTehsil(
    tehsilId: string,
    payload: TehsilPayload
  ): Observable<TehsilOption> {
    return this.http.put<TehsilOption>(
      `${this.apiBase}/locations/tehsils/${tehsilId}`,
      payload
    );
  }

  deleteTehsil(tehsilId: string): Observable<void> {
    return this.http.delete<void>(
      `${this.apiBase}/locations/tehsils/${tehsilId}`
    );
  }

  createCircle(
    tehsilId: string,
    payload: CirclePayload
  ): Observable<CircleOption> {
    return this.http.post<CircleOption>(
      `${this.apiBase}/locations/tehsils/${tehsilId}/circles`,
      payload
    );
  }

  updateCircle(
    circleId: string,
    payload: CirclePayload
  ): Observable<CircleOption> {
    return this.http.put<CircleOption>(
      `${this.apiBase}/locations/circles/${circleId}`,
      payload
    );
  }

  deleteCircle(circleId: string): Observable<void> {
    return this.http.delete<void>(
      `${this.apiBase}/locations/circles/${circleId}`
    );
  }
}
