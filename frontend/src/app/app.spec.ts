import { provideRouter, Router } from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { App } from './app';
import { environment } from '../environments/environment';
import { APP_ENVIRONMENT } from './core/app-environment';

describe('App', () => {
  let router: Router;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideRouter([]),
        { provide: APP_ENVIRONMENT, useValue: environment },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
  });

  it('renders the workspace and six market choices', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h1')?.textContent).toContain('One clear view');
    expect(compiled.querySelectorAll('.market-option')).toHaveLength(6);
  });

  it('updates the active role and user ID from the preview controls', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();

    const role = fixture.nativeElement.querySelector('#role') as HTMLSelectElement;
    role.value = 'ClaimsOfficer';
    role.dispatchEvent(new Event('change'));

    const userId = fixture.nativeElement.querySelector('#user-id') as HTMLInputElement;
    userId.value = 'officer-demo-1';
    userId.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    expect(fixture.componentInstance.context().role).toBe('ClaimsOfficer');
    expect(fixture.componentInstance.context().userId).toBe('officer-demo-1');
    expect(router.navigateByUrl).toHaveBeenCalledWith('/officer');
  });
});
