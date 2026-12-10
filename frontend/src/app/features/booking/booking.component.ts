import { Component, OnInit, inject, ChangeDetectionStrategy } from '@angular/core';
import { AsyncPipe, DatePipe, NgFor, NgIf } from '@angular/common';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatStepperModule } from '@angular/material/stepper';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { Availability, BookingDraft, MassageType, Masseur } from '../../core/models/api.models';
import { AppointmentService } from '../../core/services/appointment.service';
import { AuthService } from '../../core/services/auth.service';
import { AvailabilityService } from '../../core/services/availability.service';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { CatalogService } from '../../core/services/catalog.service';
import { addMinutes, formatPrice, roundUpToStep } from '../../shared/formatters';
import { BackButtonComponent } from '../../shared/back-button/back-button.component';

interface SlotGroup {
  dayKey: string;
  dayLabel: string;
  slots: Date[];
}

interface CalendarDay {
  date: Date;
  dayKey: string;
  dayNumber: number;
  inCurrentMonth: boolean;
  hasSlots: boolean;
  slots: Date[];
}

@Component({
  selector: 'app-booking',
  standalone: true,
  imports: [NgFor, NgIf, AsyncPipe, DatePipe, RouterLink, MatButtonModule, MatCardModule, MatStepperModule, MatSnackBarModule, BackButtonComponent],
  templateUrl: './booking.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './booking.component.scss'
})
export class BookingComponent implements OnInit {
  private readonly catalog = inject(CatalogService);
  private readonly availabilityService = inject(AvailabilityService);
  private readonly appointmentService = inject(AppointmentService);
  private readonly bookingDraft = inject(BookingDraftService);
  private readonly snackBar = inject(MatSnackBar);
  readonly auth = inject(AuthService);

  massageTypes: MassageType[] = [];
  masseurs: Masseur[] = [];
  availabilities: Availability[] = [];
  selectedIndex = 0;
  selectedDayKey = '';
  calendarView: 'month' | 'week' = 'month';
  calendarCursor = new Date();
  error = '';

  readonly draft$ = this.bookingDraft.draft$;

  ngOnInit(): void {
    const draft = this.bookingDraft.draft;
    this.selectedIndex = this.stepIndexForDraft(draft);
    this.selectedDayKey = '';
    this.calendarCursor = draft.startTime ? new Date(draft.startTime) : new Date();

    forkJoin({
      types: this.catalog.massageTypes$,
      masseurs: this.catalog.masseurs$,
      availabilities: this.availabilityService.list()
    }).subscribe({
      next: ({ types, masseurs, availabilities }) => {
        this.massageTypes = types;
        this.masseurs = masseurs;
        this.availabilities = availabilities;
      },
      error: (error) => this.error = error.message || 'Nem sikerült betölteni a foglalási adatokat.'
    });
  }

  selectMasseur(masseur: Masseur): void {
    const type = this.matchingTypeForMasseur(this.bookingDraft.draft, masseur);
    if (!masseur.userId || !type) {
      this.snackBar.open('Ehhez az időponthoz ez a masszőr nem választható.', 'OK', { duration: 3500 });
      return;
    }

    this.bookingDraft.patch({ masseurUserId: masseur.userId, massageTypeId: type.id, step: 3 });
  }

  continueFromMasseurSelection(): void {
    const draft = this.bookingDraft.draft;
    if (!draft.masseurUserId) {
      this.snackBar.open('Válassz masszőrt a továbblépéshez.', 'OK', { duration: 3000 });
      return;
    }

    this.bookingDraft.patch({ step: 4 });
    this.selectedIndex = 3;
  }

  selectMassageType(type: MassageType): void {
    this.selectedDayKey = '';
    this.calendarCursor = new Date();
    this.bookingDraft.patch({
      massageTypeId: type.id,
      startTime: undefined,
      masseurUserId: undefined,
      step: 2
    });
    this.selectedIndex = 1;
  }

  selectDay(day: CalendarDay): void {
    if (!day.hasSlots) {
      return;
    }

    this.selectedDayKey = day.dayKey;
    this.calendarCursor = day.date;
    this.bookingDraft.patch({ startTime: undefined, step: 3 });
  }

  selectSlot(slot: Date): void {
    this.bookingDraft.patch({ startTime: slot.toISOString(), masseurUserId: undefined, step: 3 });
    this.selectedIndex = 2;
  }

  backToTypes(): void {
    this.selectedDayKey = '';
    this.bookingDraft.patch({
      massageTypeId: undefined,
      startTime: undefined,
      masseurUserId: undefined,
      step: 1
    });
    this.selectedIndex = 0;
  }

  backToTimes(): void {
    this.bookingDraft.patch({ masseurUserId: undefined, step: 2 });
    this.selectedIndex = 1;
  }

  backToDays(): void {
    this.selectedDayKey = '';
    this.bookingDraft.patch({ startTime: undefined, masseurUserId: undefined, step: 2 });
    this.selectedIndex = 1;
  }

  setCalendarView(view: 'month' | 'week'): void {
    this.calendarView = view;
    this.selectedDayKey = '';
  }

  previousCalendarPage(): void {
    this.calendarCursor = this.calendarView === 'month'
      ? new Date(this.calendarCursor.getFullYear(), this.calendarCursor.getMonth() - 1, 1)
      : addMinutes(new Date(this.calendarCursor.getTime()), -7 * 24 * 60);
    this.selectedDayKey = '';
  }

  nextCalendarPage(): void {
    this.calendarCursor = this.calendarView === 'month'
      ? new Date(this.calendarCursor.getFullYear(), this.calendarCursor.getMonth() + 1, 1)
      : addMinutes(new Date(this.calendarCursor.getTime()), 7 * 24 * 60);
    this.selectedDayKey = '';
  }

  calendarTitle(): string {
    if (this.calendarView === 'month') {
      return new Intl.DateTimeFormat('hu-HU', { month: 'long', year: 'numeric' }).format(this.calendarCursor);
    }

    const days = this.weekDays();
    const first = days[0]?.date ?? this.calendarCursor;
    const last = days[days.length - 1]?.date ?? this.calendarCursor;
    return `${new Intl.DateTimeFormat('hu-HU', { month: 'short', day: 'numeric' }).format(first)} - ${new Intl.DateTimeFormat('hu-HU', { month: 'short', day: 'numeric' }).format(last)}`;
  }

  calendarDays(typeId?: string): CalendarDay[] {
    return this.calendarView === 'month' ? this.monthDays(typeId) : this.weekDays(typeId);
  }

  backToMasseurs(): void {
    this.bookingDraft.patch({ masseurUserId: undefined, step: 3 });
    this.selectedIndex = 2;
  }

  submit(): void {
    const draft = this.bookingDraft.draft;
    const session = this.auth.session;
    if (!session) {
      this.snackBar.open('Belépés vagy regisztráció után ugyaninnen folytatod.', 'OK', { duration: 3500 });
      return;
    }

    if (session.role !== 'customer') {
      this.snackBar.open('Foglalást ügyfél fiókkal lehet elküldeni.', 'OK', { duration: 4000 });
      return;
    }

    if (!draft.masseurUserId || !draft.massageTypeId || !draft.startTime) {
      return;
    }

    this.appointmentService.create(draft.masseurUserId, draft.massageTypeId, draft.startTime).subscribe({
      next: () => {
        this.bookingDraft.reset();
        this.selectedDayKey = '';
        this.selectedIndex = 0;
        this.refreshAvailabilities();
        this.snackBar.open('Foglalás elküldve. A masszőr 24 órán belül erősíti meg.', 'OK', { duration: 4500 });
      },
      error: (error) => {
        if (error.status === 401) {
          this.auth.logout();
          this.snackBar.open('A munkamenet lejárt. Jelentkezz be újra a foglalás elküldéséhez.', 'OK', { duration: 5000 });
          return;
        }

        if (error.status === 403) {
          this.snackBar.open('Foglalást ügyfél fiókkal lehet elküldeni.', 'OK', { duration: 4000 });
          return;
        }

        this.snackBar.open(error.error?.message || 'Nem sikerült elküldeni a foglalást.', 'OK', { duration: 4500 });
      }
    });
  }

  slotGroups(typeId?: string): SlotGroup[] {
    const type = this.findType(typeId);
    const draft = this.bookingDraft.draft;
    if (!type) {
      return [];
    }

    const groups = new Map<string, SlotGroup>();
    this.buildSlots(type.durationMinutes, type.id).forEach((slot) => {
      const dayKey = this.dayKey(slot);
      const existing = groups.get(dayKey);
      if (existing) {
        existing.slots.push(slot);
        return;
      }

      groups.set(dayKey, {
        dayKey,
        dayLabel: new Intl.DateTimeFormat('hu-HU', { dateStyle: 'full' }).format(slot),
        slots: [slot]
      });
    });

    return [...groups.values()];
  }

  selectedDaySlots(typeId?: string): Date[] {
    return this.slotGroups(typeId).find((group) => group.dayKey === this.selectedDayKey)?.slots ?? [];
  }

  selectedDayLabel(typeId?: string): string {
    return this.slotGroups(typeId).find((group) => group.dayKey === this.selectedDayKey)?.dayLabel ?? '';
  }

  findType(typeId?: string): MassageType | undefined {
    return this.massageTypes.find((type) => type.id === typeId);
  }

  typeOptions(): MassageType[] {
    return this.massageTypes.filter((type) => type.active);
  }

  selectedMasseur(draft: BookingDraft): Masseur | undefined {
    return this.masseurs.find((masseur) => masseur.userId === draft.masseurUserId);
  }

  availableMasseursForSlot(draft: BookingDraft): Masseur[] {
    const type = this.findType(draft.massageTypeId);
    if (!type || !draft.startTime) {
      return [];
    }

    const start = new Date(draft.startTime);
    const end = addMinutes(start, type.durationMinutes);

    return this.masseurs.filter((masseur) =>
      Boolean(masseur.userId)
      && this.masseurCanOfferType(masseur.userId!, type.id)
      && this.hasAvailability(masseur.userId!, start, end));
  }

  price(value: MassageType['price']): string {
    return formatPrice(value);
  }

  selectedPrice(typeId?: string): string {
    const type = this.findType(typeId);
    return type ? this.price(type.price) : '-';
  }

  endTime(startTime?: string, typeId?: string): Date | null {
    const type = this.findType(typeId);
    if (!startTime || !type) {
      return null;
    }

    return addMinutes(new Date(startTime), type.durationMinutes);
  }

  private refreshAvailabilities(): void {
    this.availabilityService.list().subscribe((items) => this.availabilities = items);
  }

  private buildSlots(durationMinutes: number, typeId: string): Date[] {
    const now = new Date();
    const slots = new Map<string, Date>();

    this.availabilities.filter((availability) => this.masseurCanOfferType(availability.masseurId, typeId)).forEach((availability) => {
      let cursor = roundUpToStep(new Date(availability.startTime), 30);
      const end = new Date(availability.endTime);
      while (addMinutes(cursor, durationMinutes) <= end) {
        if (cursor > now) {
          const slot = new Date(cursor);
          slots.set(slot.toISOString(), slot);
        }
        cursor = addMinutes(cursor, 30);
      }
    });

    return [...slots.values()].sort((a, b) => a.getTime() - b.getTime());
  }

  private matchingTypeForMasseur(draft: BookingDraft, masseur: Masseur): MassageType | undefined {
    if (!masseur.userId) {
      return undefined;
    }

    const selectedType = this.findType(draft.massageTypeId);
    if (!selectedType) {
      return undefined;
    }

    return this.masseurCanOfferType(masseur.userId, selectedType.id) ? selectedType : undefined;
  }

  private masseurCanOfferType(masseurUserId: string, typeId: string): boolean {
    const masseur = this.masseurs.find((item) => item.userId === masseurUserId);
    return Boolean(masseur?.massageTypeIds?.includes(typeId));
  }

  private hasAvailability(masseurUserId: string, start: Date, end: Date): boolean {
    return this.availabilities.some((availability) =>
      availability.masseurId === masseurUserId
      && new Date(availability.startTime) <= start
      && new Date(availability.endTime) >= end);
  }

  private stepIndexForDraft(draft: BookingDraft): number {
    if (draft.massageTypeId && draft.startTime && draft.masseurUserId) {
      return 3;
    }

    if (draft.massageTypeId && draft.startTime) {
      return 2;
    }

    if (draft.massageTypeId) {
      return 1;
    }

    return 0;
  }

  private monthDays(typeId?: string): CalendarDay[] {
    const firstOfMonth = new Date(this.calendarCursor.getFullYear(), this.calendarCursor.getMonth(), 1);
    const start = this.startOfWeek(firstOfMonth);
    return Array.from({ length: 42 }, (_, index) => {
      const date = new Date(start.getFullYear(), start.getMonth(), start.getDate() + index);
      return this.toCalendarDay(date, typeId, date.getMonth() === this.calendarCursor.getMonth());
    });
  }

  private weekDays(typeId?: string): CalendarDay[] {
    const start = this.startOfWeek(this.calendarCursor);
    return Array.from({ length: 7 }, (_, index) => {
      const date = new Date(start.getFullYear(), start.getMonth(), start.getDate() + index);
      return this.toCalendarDay(date, typeId, true);
    });
  }

  private toCalendarDay(date: Date, typeId?: string, inCurrentMonth = true): CalendarDay {
    const dayKey = this.dayKey(date);
    const slots = this.slotGroups(typeId).find((group) => group.dayKey === dayKey)?.slots ?? [];
    return {
      date,
      dayKey,
      dayNumber: date.getDate(),
      inCurrentMonth,
      hasSlots: slots.length > 0,
      slots
    };
  }

  private startOfWeek(date: Date): Date {
    const result = new Date(date.getFullYear(), date.getMonth(), date.getDate());
    const day = result.getDay() || 7;
    result.setDate(result.getDate() - day + 1);
    return result;
  }

  private dayKey(date: Date): string {
    const year = date.getFullYear();
    const month = `${date.getMonth() + 1}`.padStart(2, '0');
    const day = `${date.getDate()}`.padStart(2, '0');
    return `${year}-${month}-${day}`;
  }
}
