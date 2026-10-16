import { Component, computed, inject } from '@angular/core';
import { ActivatedRoute, NavigationEnd, Router, RouterLink } from '@angular/router';
import { filter, startWith } from 'rxjs';
import { toSignal } from '@angular/core/rxjs-interop';

interface BreadcrumbItem {
  readonly label: string;
  readonly url: string;
}

@Component({
  selector: 'app-breadcrumbs',
  imports: [RouterLink],
  templateUrl: './app-breadcrumbs.html',
  styleUrl: './app-breadcrumbs.scss',
})
export class AppBreadcrumbs {
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly navigationEnd = toSignal(
    this.router.events.pipe(
      filter((event): event is NavigationEnd => event instanceof NavigationEnd),
      startWith(null),
    ),
  );

  protected readonly breadcrumbs = computed(() => {
    this.navigationEnd();
    return buildBreadcrumbs(this.route.root);
  });
}

function buildBreadcrumbs(
  route: ActivatedRoute,
  url = '',
  breadcrumbs: BreadcrumbItem[] = [],
): BreadcrumbItem[] {
  const child = route.firstChild;

  if (!child) {
    return breadcrumbs;
  }

  const routeUrl = child.snapshot.url.map((segment) => segment.path).join('/');
  const nextUrl = routeUrl ? `${url}/${routeUrl}` : url;
  const label = child.snapshot.data['breadcrumb'] as string | undefined;

  if (label) {
    breadcrumbs.push({
      label,
      url: nextUrl || '/',
    });
  }

  return buildBreadcrumbs(child, nextUrl, breadcrumbs);
}
