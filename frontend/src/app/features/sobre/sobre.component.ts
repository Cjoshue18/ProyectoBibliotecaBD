import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'app-sobre',
  templateUrl: './sobre.component.html',
  styleUrl: './sobre.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SobreComponent {}
