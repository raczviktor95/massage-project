import { DatePipe, NgFor, NgIf } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { Article, MassageType, Masseur } from '../../core/models/api.models';
import { AuthService } from '../../core/services/auth.service';
import { CatalogService } from '../../core/services/catalog.service';
import { formatPrice } from '../../shared/formatters';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [DatePipe, NgFor, NgIf, RouterLink, MatButtonModule, MatCardModule],
  templateUrl: './home.component.html',
  styleUrl: './home.component.scss'
})
export class HomeComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly catalog = inject(CatalogService);

  massageTypes: MassageType[] = [];
  masseurs: Masseur[] = [];
  articles: Article[] = [];
  error = '';

  ngOnInit(): void {
    forkJoin({
      massageTypes: this.catalog.massageTypes$,
      masseurs: this.catalog.masseurs$,
      articles: this.catalog.articles$
    }).subscribe({
      next: ({ massageTypes, masseurs, articles }) => {
        this.massageTypes = massageTypes;
        this.masseurs = masseurs;
        this.articles = articles;
      },
      error: (error) => this.error = error.message || 'Nem sikerült betölteni a főoldal adatait.'
    });
  }

  price(value: MassageType['price']): string {
    return formatPrice(value);
  }

  initials(masseur: Masseur): string {
    return `${masseur.firstName.charAt(0)}${masseur.lastName.charAt(0)}`;
  }

  canBook(): boolean {
    const role = this.auth.session?.role;
    return !role || role === 'customer';
  }

  isLoggedIn(): boolean {
    return Boolean(this.auth.session);
  }
}
