import {useEffect, useState} from 'react'

interface Properties {
	targetAt: string | null
	serverTime: string
	prefix?: string
}

export function CountdownBadge({
	targetAt,
	serverTime,
	prefix = 'Ends in'
}: Properties) {
	const [nowMs, setNowMs] = useState(() => Date.now())

	useEffect(() => {
		const timer = window.setInterval(() => setNowMs(Date.now()), 1000)
		return () => window.clearInterval(timer)
	}, [])

	if (!targetAt) return null

	const serverOffset = new Date(serverTime).getTime() - Date.now()
	const remainingMs = new Date(targetAt).getTime() - (nowMs + serverOffset)

	if (remainingMs <= 0) {
		return (
			<span className='font-medium text-gray-500 text-xs'>
				Boundary reached
			</span>
		)
	}

	const totalSeconds = Math.floor(remainingMs / 1000)
	const hours = Math.floor(totalSeconds / 3600)
	const minutes = Math.floor((totalSeconds % 3600) / 60)
	const seconds = totalSeconds % 60

	const formatted =
		hours > 0
			? `${hours}h ${String(minutes).padStart(2, '0')}m ${String(seconds).padStart(2, '0')}s`
			: `${minutes}m ${String(seconds).padStart(2, '0')}s`

	return (
		<span className='font-mono text-gray-600 text-xs dark:text-gray-300'>
			{prefix} {formatted}
		</span>
	)
}
