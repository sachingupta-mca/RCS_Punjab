import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  DistrictOption,
  DistrictPayload,
  LocationHierarchy,
  BlockOption,
  BlockPayload,
} from '../models/location.models';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class LocationAdminService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.apiBaseUrl.replace(/\/$/, '');

  getHierarchy(): Observable<LocationHierarchy> {
    return this.http.get<LocationHierarchy>(
      `${this.apiBase}/locations/hierarchy/PB`,
    );
  }

  createDistrict(
    stateId: number,
    payload: DistrictPayload,
  ): Observable<DistrictOption> {
    return this.http.post<DistrictOption>(
      `${this.apiBase}/locations/states/${stateId}/districts`,
      payload,
    );
  }

  updateDistrict(
    districtId: string,
    payload: DistrictPayload,
  ): Observable<DistrictOption> {
    return this.http.put<DistrictOption>(
      `${this.apiBase}/locations/districts/${districtId}`,
      payload,
    );
  }

  deleteDistrict(districtId: string): Observable<void> {
    return this.http.delete<void>(
      `${this.apiBase}/locations/districts/${districtId}`,
    );
  }

  createBlock(
    districtId: string,
    payload: BlockPayload,
  ): Observable<BlockOption> {
    return this.http.post<BlockOption>(
      `${this.apiBase}/locations/districts/${districtId}/blocks`,
      payload,
    );
  }

  updateBlock(blockId: string, payload: BlockPayload): Observable<BlockOption> {
    return this.http.put<BlockOption>(
      `${this.apiBase}/locations/blocks/${blockId}`,
      payload,
    );
  }

  deleteBlock(blockId: string): Observable<void> {
    return this.http.delete<void>(
      `${this.apiBase}/locations/blocks/${blockId}`,
    );
  }
}
