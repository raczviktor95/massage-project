import { NgFor, NgIf } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, ChangeDetectionStrategy } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { AdminMasseurRequest, Masseur } from '../../../core/models/api.models';
import { AdminService } from '../../../core/services/admin.service';

@Component({
  selector: 'app-admin-masseurs',
  standalone: true,
  imports: [NgFor, NgIf, ReactiveFormsModule, MatButtonModule, MatCardModule, MatCheckboxModule, MatFormFieldModule, MatInputModule, MatSnackBarModule],
  templateUrl: './admin-masseurs.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './admin-masseurs.component.scss'
})
export class AdminMasseursComponent implements OnInit {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly adminService = inject(AdminService);
  private readonly snackBar = inject(MatSnackBar);

  masseurs: Masseur[] = [];
  editingMasseur: Masseur | null = null;
  loading = false;

  readonly form = this.fb.group({
    firstName: ['', Validators.required],
    lastName: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    phone: [''],
    description: [''],
    imageUrl: [''],
    password: [''],
    active: [true]
  });

  ngOnInit(): void {
    this.load();
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading = true;
    const payload = this.payload();
    const request: Observable<Masseur | void> = this.editingMasseur?.id
      ? this.adminService.updateMasseur(this.editingMasseur.id, payload)
      : this.adminService.createMasseur(payload);

    request.subscribe({
      next: () => {
        this.loading = false;
        this.snackBar.open(this.editingMasseur ? 'Masszőr módosítva.' : 'Masszőr létrehozva.', 'OK', { duration: 2500 });
        this.resetForm();
        this.load();
      },
      error: (error: HttpErrorResponse) => {
        this.loading = false;
        this.snackBar.open(error.error?.message || 'Nem sikerült menteni a masszőrt.', 'OK', { duration: 4000 });
      }
    });
  }

  edit(masseur: Masseur): void {
    this.editingMasseur = masseur;
    this.form.setValue({
      firstName: masseur.firstName,
      lastName: masseur.lastName,
      email: masseur.email,
      phone: masseur.phone,
      description: masseur.description ?? '',
      imageUrl: masseur.imageUrl ?? '',
      password: '',
      active: masseur.active
    });
  }

  delete(masseur: Masseur): void {
    if (!masseur.id || !window.confirm(`Biztosan törlöd ezt a masszőrt: ${masseur.firstName} ${masseur.lastName}?`)) {
      return;
    }

    this.adminService.deleteMasseur(masseur.id).subscribe({
      next: () => {
        if (this.editingMasseur?.id === masseur.id) {
          this.resetForm();
        }
        this.snackBar.open('Masszőr törölve.', 'OK', { duration: 2500 });
        this.load();
      },
      error: (error) => this.snackBar.open(error.error?.message || 'Nem sikerült törölni a masszőrt.', 'OK', { duration: 4000 })
    });
  }

  resetForm(): void {
    this.editingMasseur = null;
    this.form.reset({
      firstName: '',
      lastName: '',
      email: '',
      phone: '',
      description: '',
      imageUrl: '',
      password: '',
      active: true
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
    this.adminService.listMasseurs().subscribe({
      next: (items) => this.masseurs = items,
      error: (error) => this.snackBar.open(error.error?.message || 'Nem sikerült betölteni a masszőröket.', 'OK', { duration: 4000 })
    });
  }

  private payload(): AdminMasseurRequest {
    const value = this.form.getRawValue();
    return {
      firstName: value.firstName.trim(),
      lastName: value.lastName.trim(),
      email: value.email.trim(),
      phone: value.phone.trim(),
      description: value.description.trim() || undefined,
      imageUrl: value.imageUrl.trim() || undefined,
      password: value.password.trim() || undefined,
      active: value.active
    };
  }
}
