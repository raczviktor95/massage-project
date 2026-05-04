import { Injectable, inject } from '@angular/core';
import { Observable, map, shareReplay } from 'rxjs';
import { ApiService } from './api.service';
import { MassageType, Masseur } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class CatalogService {
  private readonly api = inject(ApiService);

  getMassageTypes(): Observable<MassageType[]> {
    return this.api.get<MassageType[]>('/massage-types');
  }

  getAdminMassageTypes(): Observable<MassageType[]> {
    return this.api.get<MassageType[]>('/massage-types/admin');
  }

  getMyMassageTypes(): Observable<MassageType[]> {
    return this.api.get<MassageType[]>('/massage-types/mine');
  }

  createMassageType(type: Omit<MassageType, 'id'>): Observable<MassageType> {
    return this.api.post<MassageType>('/massage-types', type);
  }

  updateMassageType(id: string, type: Omit<MassageType, 'id'>): Observable<void> {
    return this.api.put<void>(`/massage-types/${id}`, type);
  }

  deleteMassageType(id: string): Observable<void> {
    return this.api.delete<void>(`/massage-types/${id}`);
  }

  getMyMasseurProfile(): Observable<Masseur> {
    return this.api.get<Masseur>('/masseur-profile');
  }

  updateMyMasseurDescription(description: string): Observable<void> {
    return this.api.put<void>('/masseur-profile/description', { description });
  }

  updateMyMasseurMassageTypes(massageTypeIds: string[]): Observable<void> {
    return this.api.put<void>('/masseur-profile/massage-types', { massageTypeIds });
  }

  readonly massageTypes$ = this.api.get<MassageType[]>('/massage-types').pipe(
    map((items) => items.filter((item) => item.active)),
    shareReplay({ bufferSize: 1, refCount: true })
  );

  readonly masseurs$ = this.api.get<Masseur[]>('/masseurs').pipe(
    map((items) => items.filter((item) => item.active && item.userId)),
    shareReplay({ bufferSize: 1, refCount: true })
  );

  readonly activeMasseur$ = this.masseurs$.pipe(
    map((items) => {
      const masseur = items[0];
      if (!masseur) {
        throw new Error('Nincs aktív masszőr beállítva.');
      }
      return masseur;
    }),
    shareReplay({ bufferSize: 1, refCount: true })
  );
}
