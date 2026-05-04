import { Injectable } from '@angular/core';
import { BehaviorSubject } from 'rxjs';
import { BookingDraft } from '../models/api.models';

const DRAFT_KEY = 'massage.bookingDraft';

@Injectable({ providedIn: 'root' })
export class BookingDraftService {
  private readonly draftSubject = new BehaviorSubject<BookingDraft>(this.readDraft());
  readonly draft$ = this.draftSubject.asObservable();

  get draft(): BookingDraft {
    return this.draftSubject.value;
  }

  patch(patch: Partial<BookingDraft>): void {
    this.set({ ...this.draft, ...patch });
  }

  reset(): void {
    this.set({ step: 1 });
  }

  private set(draft: BookingDraft): void {
    localStorage.setItem(DRAFT_KEY, JSON.stringify(draft));
    this.draftSubject.next(draft);
  }

  private readDraft(): BookingDraft {
    const raw = localStorage.getItem(DRAFT_KEY);
    if (!raw) {
      return { step: 1 };
    }

    try {
      return JSON.parse(raw) as BookingDraft;
    } catch {
      localStorage.removeItem(DRAFT_KEY);
      return { step: 1 };
    }
  }
}
