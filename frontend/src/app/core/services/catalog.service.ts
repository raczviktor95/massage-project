import { Injectable, inject } from '@angular/core';
import { map, shareReplay } from 'rxjs';
import { ApiService } from './api.service';
import { MassageType, Masseur } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class CatalogService {
  private readonly api = inject(ApiService);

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
