import { Component, EventEmitter, Output, ChangeDetectionStrategy } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';

@Component({
  selector: 'app-back-button',
  standalone: true,
  imports: [MatButtonModule],
  templateUrl: './back-button.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './back-button.component.scss'
})
export class BackButtonComponent {
  @Output() back = new EventEmitter<void>();
}
