import Box from '@mui/material/Box'
import Typography from '@mui/material/Typography'
import { YouTubeFrame } from '../../../components/YouTubeFrame'

export function VideoEmbed({ videoId, title }: { videoId: string; title: string }) {
  return (
    <Box component="section" sx={{ displayPrint: 'none' }}>
      <Typography variant="h5" component="h2" gutterBottom>
        Відео
      </Typography>
      <YouTubeFrame videoId={videoId} title={title} />
    </Box>
  )
}
