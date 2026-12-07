import {useEffect, useRef, useState} from 'react'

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
	const offsetRef = useRef<number | null>(null)
	if (offsetRef.current === null) {
		const serverMs = Date.parse(serverTime)
		offsetRef.current = Number.isNaN(serverMs) ? 0 : serverMs - Date.now()
	}

	const [, setTick] = useState(0)

	useEffect(() => {
		if (!targetAt) return
		const intervalId = globalThis.setInterval(() => {
			setTick(t => t + 1)
		}, 1000)
		return () => globalThis.clearInterval(intervalId)
	}, [targetAt])

	if (!targetAt) return null

	const targetMs = Date.parse(targetAt)
	if (Number.isNaN(targetMs)) return null

	const remainingMs = targetMs - (Date.now() + offsetRef.current)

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
		<span className='font-mono text-gray-600 text-xs tabular-nums dark:text-gray-300'>
			{prefix} {formatted}
		</span>
	)
}
