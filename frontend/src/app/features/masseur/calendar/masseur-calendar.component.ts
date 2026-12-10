import { DatePipe, NgFor, NgIf } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule, NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { MatAutocompleteModule } from '@angular/material/autocomplete';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { Appointment, Availability, Customer, ManualAppointmentRequest, MassageType } from '../../../core/models/api.models';
import { AppointmentService } from '../../../core/services/appointment.service';
import { AvailabilityService } from '../../../core/services/availability.service';
import { CatalogService } from '../../../core/services/catalog.service';
import { CustomerService } from '../../../core/services/customer.service';

type AppointmentCustomerMode = 'guest' | 'registered';

interface AppointmentDay {
  dayKey: string;
  label: string;
  appointments: Appointment[];
}

interface CalendarBlock {
  id: string;
  kind: 'confirmed' | 'free';
  startTime: string;
  endTime: string;
  title: string;
  subtitle?: string;
  phone?: string;
}

interface CalendarDay {
  dayKey: string;
  date: Date;
  label: string;
  shortLabel: string;
  blocks: CalendarBlock[];
}

@Component({
  selector: 'app-masseur-calendar',
  standalone: true,
  imports: [
    NgFor,
    NgIf,
    DatePipe,
    FormsModule,
    ReactiveFormsModule,
    MatAutocompleteModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatSnackBarModule
  ],
  templateUrl: './masseur-calendar.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './masseur-calendar.component.scss'
})
export class MasseurCalendarComponent implements OnInit {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly appointmentsService = inject(AppointmentService);
  private readonly availabilityService = inject(AvailabilityService);
  private readonly catalog = inject(CatalogService);
  private readonly customerService = inject(CustomerService);
  private readonly snackBar = inject(MatSnackBar);

  appointments: Appointment[] = [];
  availabilities: Availability[] = [];
  appointmentDays: AppointmentDay[] = [];
  calendarDays: CalendarDay[] = [];
  massageTypes: MassageType[] = [];
  customersList: Customer[] = [];
  moveValues: Record<string, string> = {};
  viewMode: 'list' | 'calendar' = 'list';
  weekCursor = new Date();
  manualLoading = false;
  manualError = '';

  readonly manualForm = this.fb.group({
    mode: this.fb.control<AppointmentCustomerMode>('guest', Validators.required),
    customerUserId: [''],
    customerSearch: [''],
    customerName: [''],
    customerPhone: [''],
    massageTypeId: ['', Validators.required],
    date: [this.dateInputValue(new Date()), Validators.required],
    start: ['09:00', Validators.required]
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    forkJoin({
      appointments: this.appointmentsService.list(),
      availabilities: this.availabilityService.listMine(),
      massageTypes: this.catalog.getMyMassageTypes(),
      customers: this.customerService.list()
    }).subscribe(({ appointments, availabilities, massageTypes, customers }) => {
      this.appointments = [...appointments].sort((a, b) => new Date(a.startTime).getTime() - new Date(b.startTime).getTime());
      this.availabilities = [...availabilities].sort((a, b) => new Date(a.startTime).getTime() - new Date(b.startTime).getTime());
      this.appointmentDays = this.groupByDay(this.appointments);
      this.massageTypes = massageTypes.filter((type) => type.active);
      this.customersList = customers
        .filter((customer) => customer.userId)
        .sort((a, b) => this.customerLabel(a).localeCompare(this.customerLabel(b), 'hu'));
      if (!this.manualForm.controls.massageTypeId.value && this.massageTypes[0]) {
        this.manualForm.controls.massageTypeId.setValue(this.massageTypes[0].id);
      }
      this.calendarDays = this.buildCalendarDays(this.appointments, this.availabilities);
    });
  }

  setViewMode(viewMode: 'list' | 'calendar'): void {
    this.viewMode = viewMode;
  }

  previousWeek(): void {
    this.weekCursor = this.addDays(this.weekCursor, -7);
    this.calendarDays = this.buildCalendarDays(this.appointments, this.availabilities);
  }

  nextWeek(): void {
    this.weekCursor = this.addDays(this.weekCursor, 7);
    this.calendarDays = this.buildCalendarDays(this.appointments, this.availabilities);
  }

  currentWeek(): void {
    this.weekCursor = new Date();
    this.calendarDays = this.buildCalendarDays(this.appointments, this.availabilities);
  }

  weekTitle(): string {
    const start = this.startOfWeek(this.weekCursor);
    const end = this.addDays(start, 6);
    const formatter = new Intl.DateTimeFormat('hu-HU', { month: 'short', day: 'numeric' });
    return `${formatter.format(start)} - ${formatter.format(end)}`;
  }

  massageTypeName(id: string): string {
    return this.massageTypes.find((type) => type.id === id)?.name || 'Masszázs';
  }

  statusLabel(status: Appointment['status']): string {
    switch (status) {
      case 'pending':
        return 'Függőben';
      case 'confirmed':
        return 'Elfogadva';
      case 'cancelled':
        return 'Elutasítva';
      case 'completed':
        return 'Teljesítve';
      case 'no_show':
        return 'Nem jött el';
    }
  }

  setManualMode(mode: AppointmentCustomerMode): void {
    this.manualForm.controls.mode.setValue(mode);
    this.manualError = '';
  }

  filteredCustomers(): Customer[] {
    const term = this.normalizeSearch(this.manualForm.controls.customerSearch.value);
    if (!term) {
      return this.customersList;
    }

    return this.customersList.filter((customer) => {
      const haystack = this.normalizeSearch([
        this.customerLabel(customer),
        customer.email,
        customer.phone
      ].filter(Boolean).join(' '));
      return haystack.includes(term);
    });
  }

  selectManualCustomer(customerUserId: string): void {
    const customer = this.customersList.find((item) => item.userId === customerUserId);
    if (!customer?.userId) {
      return;
    }

    this.manualForm.patchValue({
      customerUserId: customer.userId,
      customerSearch: this.customerLabel(customer)
    });
    this.manualError = '';
  }

  clearManualCustomerIfMismatch(): void {
    const selected = this.customersList.find((customer) => customer.userId === this.manualForm.controls.customerUserId.value);
    if (!selected) {
      return;
    }

    if (this.manualForm.controls.customerSearch.value.trim() !== this.customerLabel(selected)) {
      this.manualForm.controls.customerUserId.setValue('');
    }
  }

  createManualAppointment(): void {
    if (this.manualForm.invalid) {
      this.manualForm.markAllAsTouched();
      return;
    }

    const value = this.manualForm.getRawValue();
    const request: ManualAppointmentRequest = {
      massageTypeId: value.massageTypeId,
      startTime: new Date(`${value.date}T${value.start}`).toISOString()
    };

    if (value.mode === 'registered') {
      if (!value.customerUserId) {
        this.manualError = 'Válassz regisztrált vendéget.';
        return;
      }

      request.customerUserId = value.customerUserId;
    } else {
      const customerName = value.customerName.trim();
      const customerPhone = value.customerPhone.trim();
      if (!customerName || !customerPhone) {
        this.manualError = 'Külsős vendéghez név és telefonszám szükséges.';
        return;
      }

      request.customerName = customerName;
      request.customerPhone = customerPhone;
    }

    this.manualLoading = true;
    this.manualError = '';
    this.appointmentsService.createManual(request).subscribe({
      next: () => {
        this.manualLoading = false;
        this.manualForm.patchValue({
          customerName: '',
          customerPhone: '',
          start: '09:00'
        });
        this.afterAction('Időpont felvéve és elfogadva.');
      },
      error: (error: HttpErrorResponse) => {
        this.manualLoading = false;
        this.manualError = error.error?.message || 'Nem sikerült felvenni az időpontot.';
      }
    });
  }

  customerLabel(customer: Customer): string {
    return `${customer.firstName} ${customer.lastName}`.trim() || customer.email;
  }

  customerOptionMeta(customer: Customer): string {
    return customer.phone || customer.email;
  }

  confirm(id: string): void {
    this.appointmentsService.confirm(id).subscribe({
      next: () => this.afterAction('Foglalás elfogadva.'),
      error: (error) => this.showError(error)
    });
  }

  reject(id: string): void {
    this.appointmentsService.reject(id).subscribe({
      next: () => this.afterAction('Foglalás elutasítva.'),
      error: (error) => this.showError(error)
    });
  }

  complete(id: string): void {
    this.appointmentsService.complete(id).subscribe({
      next: () => this.afterAction('Foglalás teljesítve.'),
      error: (error) => this.showError(error)
    });
  }

  markNoShow(id: string): void {
    this.appointmentsService.markNoShow(id).subscribe({
      next: () => this.afterAction('Nem megjelenés rögzítve.'),
      error: (error) => this.showError(error)
    });
  }

  move(id: string): void {
    const value = this.moveValues[id];
    if (!value) {
      this.snackBar.open('Adj meg új időpontot.', 'OK', { duration: 3000 });
      return;
    }

    this.appointmentsService.move(id, new Date(value).toISOString()).subscribe({
      next: () => this.afterAction('Foglalás mozgatva.'),
      error: (error) => this.showError(error)
    });
  }

  private afterAction(message: string): void {
    this.snackBar.open(message, 'OK', { duration: 2500 });
    this.load();
  }

  private showError(error: { error?: { message?: string } }): void {
    this.snackBar.open(error.error?.message || 'A művelet sikertelen.', 'OK', { duration: 4000 });
  }

  private groupByDay(appointments: Appointment[]): AppointmentDay[] {
    const groups = new Map<string, AppointmentDay>();

    appointments.forEach((appointment) => {
      const start = new Date(appointment.startTime);
      const dayKey = this.dayKey(start);
      const existing = groups.get(dayKey);
      if (existing) {
        existing.appointments.push(appointment);
        return;
      }

      groups.set(dayKey, {
        dayKey,
        label: new Intl.DateTimeFormat('hu-HU', { dateStyle: 'full' }).format(start),
        appointments: [appointment]
      });
    });

    return [...groups.values()];
  }

  private buildCalendarDays(appointments: Appointment[], availabilities: Availability[]): CalendarDay[] {
    const groups = new Map<string, CalendarDay>();
    const freeBlockKeys = new Set<string>();
    const weekStart = this.startOfWeek(this.weekCursor);

    Array.from({ length: 7 }, (_, index) => this.addDays(weekStart, index)).forEach((date) => {
      const dayKey = this.dayKey(date);
      groups.set(dayKey, {
        dayKey,
        date,
        label: new Intl.DateTimeFormat('hu-HU', { weekday: 'long', month: 'long', day: 'numeric' }).format(date),
        shortLabel: new Intl.DateTimeFormat('hu-HU', { weekday: 'short' }).format(date),
        blocks: []
      });
    });

    appointments
      .filter((appointment) => appointment.status === 'confirmed')
      .forEach((appointment) => {
        this.addCalendarBlock(groups, new Date(appointment.startTime), {
          id: `appointment-${appointment.id}`,
          kind: 'confirmed',
          startTime: appointment.startTime,
          endTime: appointment.endTime,
          title: appointment.customerName || 'Vendég',
          subtitle: this.massageTypeName(appointment.massageTypeId),
          phone: appointment.customerPhone
        });
      });

    availabilities.forEach((availability) => {
      const freeBlockKey = `${availability.startTime}|${availability.endTime}`;
      if (freeBlockKeys.has(freeBlockKey)) {
        return;
      }

      freeBlockKeys.add(freeBlockKey);
      this.addCalendarBlock(groups, new Date(availability.startTime), {
        id: `availability-${availability.id}`,
        kind: 'free',
        startTime: availability.startTime,
        endTime: availability.endTime,
        title: 'Szabad idősáv',
        subtitle: 'Még nincs vendég'
      });
    });

    return [...groups.values()]
      .map((day) => ({
        ...day,
        blocks: day.blocks.sort((a, b) => new Date(a.startTime).getTime() - new Date(b.startTime).getTime())
      }))
      .sort((a, b) => a.dayKey.localeCompare(b.dayKey));
  }

  private addCalendarBlock(groups: Map<string, CalendarDay>, date: Date, block: CalendarBlock): void {
    const dayKey = this.dayKey(date);
    const existing = groups.get(dayKey);
    if (existing) {
      existing.blocks.push(block);
    }
  }

  private startOfWeek(date: Date): Date {
    const result = new Date(date.getFullYear(), date.getMonth(), date.getDate());
    const day = result.getDay() || 7;
    result.setDate(result.getDate() - day + 1);
    return result;
  }

  private addDays(date: Date, days: number): Date {
    return new Date(date.getFullYear(), date.getMonth(), date.getDate() + days);
  }

  private normalizeSearch(value: string): string {
    return value
      .trim()
      .toLocaleLowerCase('hu-HU')
      .normalize('NFD')
      .replace(/[\u0300-\u036f]/g, '');
  }

  private dateInputValue(date: Date): string {
    const year = date.getFullYear();
    const month = `${date.getMonth() + 1}`.padStart(2, '0');
    const day = `${date.getDate()}`.padStart(2, '0');
    return `${year}-${month}-${day}`;
  }

  private dayKey(date: Date): string {
    const year = date.getFullYear();
    const month = `${date.getMonth() + 1}`.padStart(2, '0');
    const day = `${date.getDate()}`.padStart(2, '0');
    return `${year}-${month}-${day}`;
  }
}
