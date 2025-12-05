import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { map, shareReplay } from 'rxjs/operators';
import {
  CircleOption,
  DistrictOption,
  LocationHierarchy,
  TehsilOption,
} from '../models/location.models';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class LocationService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.apiBaseUrl.replace(/\/$/, '');
  private readonly hierarchy$ = this.http
    .get<LocationHierarchy>(`${this.apiBase}/locations/hierarchy/PB`)
    .pipe(shareReplay({ bufferSize: 1, refCount: true }));

  getPunjabHierarchy(): Observable<LocationHierarchy> {
    return this.hierarchy$;
  }

  getDistricts(): Observable<DistrictOption[]> {
    return this.getPunjabHierarchy().pipe(
      map((hierarchy) => hierarchy.districts ?? [])
    );
  }

  getTehsils(districtId: string): Observable<TehsilOption[]> {
    return this.getDistricts().pipe(
      map((districts) => {
        const district = districts.find((entry) => entry.id === districtId);
        return district?.tehsils ?? [];
      })
    );
  }

  getCircles(districtId: string, tehsilId: string): Observable<CircleOption[]> {
    return this.getTehsils(districtId).pipe(
      map((tehsils) => {
        const tehsil = tehsils.find((entry) => entry.id === tehsilId);
        return tehsil?.circles ?? [];
      })
    );
  }
}
