import {lazy, Suspense} from 'react'
import {ErrorBoundary, type FallbackProps} from 'react-error-boundary'
import {Route, Routes} from 'react-router'
import {Header} from '@/components/Header'
import {LoadingOrError} from '@/components/LoadingOrError'
import {Gallery} from '@/pages/Gallery'

const Details = lazy(async () =>
	import('@/pages/Details').then(m => ({default: m.Details}))
)

function renderError({error}: FallbackProps) {
	return <LoadingOrError error={error} />
}

export function App() {
	return (
		<div className='min-h-screen bg-white text-gray-900 dark:bg-gray-950 dark:text-gray-100'>
			<Header />
			<main>
				<ErrorBoundary fallbackRender={renderError}>
					<Suspense fallback={<LoadingOrError />}>
						<Routes>
							<Route element={<Gallery />} index={true} />
							<Route element={<Details />} path=':auctionId' />
						</Routes>
					</Suspense>
				</ErrorBoundary>
			</main>
		</div>
	)
}
