import { NgFor, NgIf } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, ChangeDetectionStrategy } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable, forkJoin } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { MassageType } from '../../../core/models/api.models';
import { AuthService } from '../../../core/services/auth.service';
import { CatalogService } from '../../../core/services/catalog.service';
import { formatPrice } from '../../../shared/formatters';

type MassageTypePayload = Omit<MassageType, 'id'>;

@Component({
  selector: 'app-massage-types',
  standalone: true,
  imports: [
    NgFor,
    NgIf,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatCheckboxModule,
    MatFormFieldModule,
    MatInputModule,
    MatSnackBarModule
  ],
  templateUrl: './massage-types.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './massage-types.component.scss'
})
export class MassageTypesComponent implements OnInit {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly auth = inject(AuthService);
  private readonly catalog = inject(CatalogService);
  private readonly snackBar = inject(MatSnackBar);

  massageTypes: MassageType[] = [];
  selectedTypeIds = new Set<string>();
  editingType: MassageType | null = null;
  loading = false;

  readonly form = this.fb.group({
    name: ['', [Validators.required, Validators.maxLength(80)]],
    description: [''],
    imageUrl: [''],
    durationMinutes: [60, [Validators.required, Validators.min(1), Validators.max(480)]],
    price: [0, [Validators.required, Validators.min(0), Validators.max(999999)]],
    active: [true]
  });

  ngOnInit(): void {
    this.load();
  }

  isAdmin(): boolean {
    return this.auth.session?.role === 'admin';
  }

  submit(): void {
    if (!this.isAdmin()) {
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading = true;
    const payload = this.formPayload();
    const request: Observable<MassageType | void> = this.editingType
      ? this.catalog.updateMassageType(this.editingType.id, payload)
      : this.catalog.createMassageType(payload);

    request.subscribe({
      next: () => {
        this.snackBar.open(this.editingType ? 'Masszázstípus módosítva.' : 'Masszázstípus létrehozva.', 'OK', { duration: 2500 });
        this.resetForm();
        this.load();
      },
      error: (error: HttpErrorResponse) => {
        this.loading = false;
        this.snackBar.open(error.error?.message || 'Nem sikerült menteni a masszázstípust.', 'OK', { duration: 4000 });
      }
    });
  }

  edit(type: MassageType): void {
    if (!this.isAdmin()) {
      return;
    }

    this.editingType = type;
    this.form.setValue({
      name: type.name,
      description: type.description ?? '',
      imageUrl: type.imageUrl ?? '',
      durationMinutes: type.durationMinutes,
      price: this.priceNumber(type.price),
      active: type.active
    });
  }

  delete(type: MassageType): void {
    if (!this.isAdmin()) {
      return;
    }

    const confirmed = window.confirm(`Biztosan törlöd ezt a masszázstípust: ${type.name}?`);
    if (!confirmed) {
      return;
    }

    this.loading = true;
    this.catalog.deleteMassageType(type.id).subscribe({
      next: () => {
        this.snackBar.open('Masszázstípus törölve.', 'OK', { duration: 2500 });
        if (this.editingType?.id === type.id) {
          this.resetForm();
        }
        this.load();
      },
      error: (error: HttpErrorResponse) => {
        this.loading = false;
        this.snackBar.open(error.error?.message || 'Nem sikerült törölni a masszázstípust.', 'OK', { duration: 4000 });
      }
    });
  }

  resetForm(): void {
    this.editingType = null;
    this.form.reset({
      name: '',
      description: '',
      imageUrl: '',
      durationMinutes: 60,
      price: 0,
      active: true
    });
  }

  price(value: MassageType['price']): string {
    return formatPrice(value);
  }

  isSelected(type: MassageType): boolean {
    return this.selectedTypeIds.has(type.id);
  }

  toggleType(type: MassageType, checked: boolean): void {
    if (checked) {
      this.selectedTypeIds.add(type.id);
      return;
    }

    this.selectedTypeIds.delete(type.id);
  }

  saveSelection(): void {
    this.loading = true;
    this.catalog.updateMyMasseurMassageTypes([...this.selectedTypeIds]).subscribe({
      next: () => {
        this.loading = false;
        this.snackBar.open('Vállalt masszázstípusok mentve.', 'OK', { duration: 2500 });
      },
      error: (error: HttpErrorResponse) => {
        this.loading = false;
        this.snackBar.open(error.error?.message || 'Nem sikerült menteni a vállalt típusokat.', 'OK', { duration: 4000 });
      }
    });
  }

  onImageSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) {
      return;
    }

    if (!file.type.startsWith('image/')) {
      this.snackBar.open('Csak képfájlt lehet feltölteni.', 'OK', { duration: 3000 });
      input.value = '';
      return;
    }

    if (file.size > 5_000_000) {
      this.snackBar.open('A kép legfeljebb 5 MB lehet.', 'OK', { duration: 4000 });
      input.value = '';
      return;
    }

    const reader = new FileReader();
    reader.onload = () => this.form.controls.imageUrl.setValue(String(reader.result || ''));
    reader.readAsDataURL(file);
  }

  removeImage(): void {
    this.form.controls.imageUrl.setValue('');
  }

  private load(): void {
    this.loading = true;

    if (this.isAdmin()) {
      this.catalog.getAdminMassageTypes().subscribe({
        next: (items) => {
          this.massageTypes = items;
          this.loading = false;
        },
        error: (error: HttpErrorResponse) => {
          this.loading = false;
          this.snackBar.open(error.error?.message || 'Nem sikerült betölteni a masszázstípusokat.', 'OK', { duration: 4000 });
        }
      });
      return;
    }

    forkJoin({
      types: this.catalog.getMassageTypes(),
      profile: this.catalog.getMyMasseurProfile()
    }).subscribe({
      next: ({ types, profile }) => {
        this.massageTypes = types;
        this.selectedTypeIds = new Set(profile.massageTypeIds ?? []);
        this.loading = false;
      },
      error: (error: HttpErrorResponse) => {
        this.loading = false;
        this.snackBar.open(error.error?.message || 'Nem sikerült betölteni a masszázstípusokat.', 'OK', { duration: 4000 });
      }
    });
  }

  private formPayload(): MassageTypePayload {
    const value = this.form.getRawValue();
    return {
      name: value.name.trim(),
      description: value.description.trim() || undefined,
      imageUrl: value.imageUrl.trim() || undefined,
      durationMinutes: value.durationMinutes,
      price: value.price,
      active: value.active
    };
  }

  private priceNumber(value: MassageType['price']): number {
    if (typeof value === 'number') {
      return value;
    }

    return Number(value.$numberDecimal);
  }
}
